<?php
declare(strict_types=1);

namespace App\Services;

use App\Core\Config;
use App\Core\Database;
use App\Core\Request;
use App\Middleware\AuthMiddleware;
use PDO;

/**
 * Xử lý đăng nhập / đăng xuất / đổi mật khẩu.
 * Tương thích 100% với mật khẩu MD5 đang lưu trong tblcanbo.password (theo quyết định chốt).
 */
final class AuthService
{
    private PDO $pdo;
    private RbacService $rbac;

    public function __construct(?PDO $pdo = null)
    {
        $this->pdo = $pdo ?? Database::pdo();
        $this->rbac = new RbacService($this->pdo);
    }

    /**
     * @return array{ok: bool, status?: int, code?: string, message?: string, data?: array<string, mixed>}
     */
    public function login(string $email, string $password, Request $request): array
    {
        $email = trim($email);
        if ($email === '' || $password === '') {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'VALIDATION_ERROR',
                'message' => 'Vui lòng nhập đầy đủ email và mật khẩu.',
            ];
        }

        $stmt = $this->pdo->prepare(
            'SELECT id, ma_i, abc, hoten, gioitinh, phongban, chucdanh, email, password, level, trangthai, quyenpd, quyenxl, quyengv, quyentdtt, quyenlc
             FROM tblcanbo
             WHERE LOWER(email) = LOWER(:email)
             LIMIT 1'
        );
        $stmt->execute([':email' => $email]);
        $canbo = $stmt->fetch();

        if (!$canbo) {
            return [
                'ok' => false,
                'status' => 401,
                'code' => 'INVALID_CREDENTIALS',
                'message' => 'Email hoặc mật khẩu không chính xác.',
            ];
        }

        // Fix lỗ hổng AUD-SEC-02: bắt buộc kiểm tra trạng thái Enable
        if (strcasecmp((string) $canbo['trangthai'], 'Enable') !== 0) {
            return [
                'ok' => false,
                'status' => 403,
                'code' => 'ACCOUNT_DISABLED',
                'message' => 'Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.',
            ];
        }

        $canboId = (int) $canbo['id'];
        $authMeta = $this->ensureUserAuthRow($canboId);

        // Kiểm tra khóa tạm thời do nhập sai quá nhiều lần (lũy tiến kiểu Apple)
        $lockedUntilStr = (string) ($authMeta['locked_until'] ?? '');
        $remainSeconds = $lockedUntilStr !== '' ? (strtotime($lockedUntilStr) - time()) : 0;
        if ($remainSeconds > 0) {
            $unlockAt = date('H:i:s', strtotime($lockedUntilStr));
            $remainText = $remainSeconds >= 60
                ? sprintf('%d phút %d giây', intdiv($remainSeconds, 60), $remainSeconds % 60)
                : sprintf('%d giây', $remainSeconds);
            return [
                'ok' => false,
                'status' => 429,
                'code' => 'ACCOUNT_LOCKED',
                'message' => sprintf(
                    'Tài khoản đang tạm khóa do nhập sai %d lần. Vui lòng thử lại sau %s (mở khóa lúc %s).',
                    (int) ($authMeta['failed_attempts'] ?? 0),
                    $remainText,
                    $unlockAt
                ),
                'details' => [
                    'locked_until' => $lockedUntilStr,
                    'remaining_seconds' => $remainSeconds,
                    'failed_attempts' => (int) ($authMeta['failed_attempts'] ?? 0),
                ],
            ];
        }

        // Giữ nguyên MD5 tương thích với tblcanbo.password
        $storedHash = strtolower(trim((string) $canbo['password']));
        $inputHash = md5($password);

        if ($storedHash === '' || !hash_equals($storedHash, $inputHash)) {
            $failInfo = $this->recordFailedLogin($canboId, (int) ($authMeta['failed_attempts'] ?? 0));
            return [
                'ok' => false,
                'status' => $failInfo['locked_minutes'] > 0 ? 429 : 401,
                'code' => $failInfo['locked_minutes'] > 0 ? 'ACCOUNT_LOCKED' : 'INVALID_CREDENTIALS',
                'message' => $failInfo['locked_minutes'] > 0
                    ? sprintf('Email hoặc mật khẩu không chính xác. Đã nhập sai %d lần — tài khoản bị tạm khóa %d phút.', $failInfo['failed_attempts'], $failInfo['locked_minutes'])
                    : sprintf('Email hoặc mật khẩu không chính xác. (%s)', $failInfo['hint']),
            ];
        }

        // Đồng bộ chênh lệch giờ hệ thống với Internet (cache 6 giờ, timeout 1.5s) ngay khi đăng nhập
        $clockSync = TotpService::syncClockOffsetIfNeeded($this->pdo);

        // Kiểm tra xác thực 2 bước (Google Authenticator / mã dự phòng) TRƯỚC khi kiểm tra phiên trùng
        $totpSecret = trim((string) ($authMeta['totp_secret'] ?? ''));
        $totpEnabled = ((int) ($authMeta['totp_enabled'] ?? 0) === 1) && $totpSecret !== '';
        $usedTotpStep = null;
        $consumedBackupJson = null;
        $usedBackupCode = false;

        if ($totpEnabled) {
            $totpCode = trim((string) $request->input('totp_code', ''));
            if ($totpCode === '') {
                return [
                    'ok' => false,
                    'status' => 401,
                    'code' => '2FA_REQUIRED',
                    'message' => 'Tài khoản đã bật xác thực 2 bước. Vui lòng nhập mã 6 số từ Google Authenticator hoặc mã dự phòng.',
                    'details' => [
                        'backup_codes_remaining' => TotpService::countBackupCodes(isset($authMeta['totp_backup_codes']) ? (string) $authMeta['totp_backup_codes'] : null),
                    ],
                ];
            }

            $verifyRes = TotpService::verifyCode(
                $totpSecret,
                $totpCode,
                isset($authMeta['totp_last_step']) && $authMeta['totp_last_step'] !== null ? (int) $authMeta['totp_last_step'] : null,
                (int) ($clockSync['offset'] ?? 0),
                1
            );

            if ($verifyRes['valid']) {
                $usedTotpStep = $verifyRes['step'];
            } else {
                $backupRes = TotpService::verifyAndConsumeBackupCode(
                    $totpCode,
                    isset($authMeta['totp_backup_codes']) ? (string) $authMeta['totp_backup_codes'] : null
                );
                if ($backupRes['valid']) {
                    $usedBackupCode = true;
                    $consumedBackupJson = $backupRes['updated_json'];
                } else {
                    $failInfo = $this->recordFailedLogin($canboId, (int) ($authMeta['failed_attempts'] ?? 0));
                    return [
                        'ok' => false,
                        'status' => $failInfo['locked_minutes'] > 0 ? 429 : 401,
                        'code' => $failInfo['locked_minutes'] > 0 ? 'ACCOUNT_LOCKED' : 'INVALID_2FA_CODE',
                        'message' => $failInfo['locked_minutes'] > 0
                            ? sprintf('Mã xác thực 2 bước không đúng. Đã nhập sai %d lần — tài khoản bị tạm khóa %d phút.', $failInfo['failed_attempts'], $failInfo['locked_minutes'])
                            : sprintf('Mã xác thực 2 bước (hoặc mã dự phòng) không đúng hoặc đã hết hiệu lực. (%s)', $failInfo['hint']),
                    ];
                }
            }
        }

        $forceTakeover = filter_var($request->input('force_takeover', false), FILTER_VALIDATE_BOOLEAN);
        $requirePasswordChange = filter_var($request->input('require_password_change', false), FILTER_VALIDATE_BOOLEAN);

        // Kiểm tra duy nhất 1 phiên đăng nhập / tài khoản
        AuthMiddleware::bootSession();
        $existingToken = trim((string) ($authMeta['active_session_token'] ?? ''));
        $existingActivity = (string) ($authMeta['last_activity_at'] ?? '');
        $currentSessToken = trim((string) ($_SESSION['session_token'] ?? ''));
        $isOtherSessionActive = (
            $existingToken !== ''
            && $existingActivity !== ''
            && (time() - strtotime($existingActivity)) <= 660
            && ($currentSessToken === '' || !hash_equals($existingToken, $currentSessToken))
        );

        if ($isOtherSessionActive && !$forceTakeover) {
            return [
                'ok' => false,
                'status' => 409,
                'code' => 'ACTIVE_SESSION_EXISTS',
                'message' => 'Tài khoản của bạn đang đăng nhập ở máy khác, nếu là bạn thì bấm nút xác nhận đăng xuất ở máy kia, nếu không phải bạn thì yêu cầu đổi mật khẩu.',
                'details' => [
                    'last_login_ip' => (string) ($authMeta['last_login_ip'] ?? ''),
                    'last_user_agent' => (string) ($authMeta['last_user_agent'] ?? ''),
                    'last_activity_at' => $existingActivity,
                ],
            ];
        }

        // Kiểm tra xem có đang dùng mật khẩu mặc định hay không
        /** @var array<int, string> $defaultPasswords */
        $defaultPasswords = (array) Config::get('security.default_passwords', ['Pcn@12345', 'cnhq@12345']);
        $isDefaultPass = false;
        foreach ($defaultPasswords as $def) {
            if (hash_equals(md5($def), $storedHash)) {
                $isDefaultPass = true;
                break;
            }
        }
        $mustChange = $isDefaultPass || $requirePasswordChange || ((int) ($authMeta['must_change_password'] ?? 0) === 1);
        $newSessionToken = bin2hex(random_bytes(32));

        $upd = $this->pdo->prepare(
            'UPDATE sys_user_auth
             SET failed_attempts = 0,
                 locked_until = NULL,
                 must_change_password = :must_change,
                 last_login_at = NOW(),
                 last_login_ip = :ip,
                 last_user_agent = :ua,
                 active_session_token = :stok,
                 last_activity_at = NOW()
             WHERE canbo_id = :id'
        );
        $upd->execute([
            ':must_change' => $mustChange ? 1 : 0,
            ':ip' => $request->ip(),
            ':ua' => $request->userAgent(),
            ':stok' => $newSessionToken,
            ':id' => $canboId,
        ]);

        // Chỉ đánh dấu step TOTP đã dùng / tiêu hủy mã dự phòng sau khi đã qua bước kiểm tra phiên trùng
        if ($usedTotpStep !== null) {
            try {
                $this->pdo->prepare('UPDATE sys_user_auth SET totp_last_step = :step WHERE canbo_id = :id')
                    ->execute([':step' => $usedTotpStep, ':id' => $canboId]);
            } catch (\Throwable) {
            }
        } elseif ($usedBackupCode) {
            try {
                $this->pdo->prepare('UPDATE sys_user_auth SET totp_backup_codes = :codes WHERE canbo_id = :id')
                    ->execute([':codes' => $consumedBackupJson, ':id' => $canboId]);
            } catch (\Throwable) {
            }
        }

        // Thiết lập session an toàn (rotate session ID chống Session Fixation)
        session_regenerate_id(true);
        $_SESSION['canbo_id'] = $canboId;
        $_SESSION['session_token'] = $newSessionToken;
        $_SESSION['login_at'] = time();
        $_SESSION['csrf_token'] = bin2hex(random_bytes(32));

        $loginNote = $forceTakeover
            ? ($requirePasswordChange ? 'Đăng nhập Web App (thu hồi phiên máy khác & yêu cầu đổi mật khẩu)' : 'Đăng nhập Web App (xác nhận đăng xuất phiên máy khác)')
            : 'Đăng nhập Web App thành công';
        if ($usedBackupCode) {
            $loginNote .= ' [2FA: dùng mã dự phòng]';
        } elseif ($totpEnabled) {
            $loginNote .= ' [2FA: Google Authenticator]';
        }
        $this->writeLegacyLog((string) $canbo['email'], $loginNote, 'tblcanbo', $request->ip());

        $rbacContext = $this->rbac->getUserAccessContext($canboId, $canbo);

        $quyenpd = ((int) ($canbo['quyenpd'] ?? 0) === 1) || !empty($rbacContext['delegated_quyenpd']);
        $chucDanhStr = (string) ($canbo['chucdanh'] ?? '');
        $isDirector = mb_stripos($chucDanhStr, 'giám đốc') !== false
            || in_array('LANH_DAO_TT', $rbacContext['roles'], true);
        $canApproveStopResume = $quyenpd
            || $isDirector
            || in_array('SUPER_ADMIN', $rbacContext['roles'], true)
            || in_array('batch.approve_pdnb', $rbacContext['permissions'], true);

        return [
            'ok' => true,
            'data' => [
                'user' => [
                    'id' => $canboId,
                    'email' => (string) $canbo['email'],
                    'hoten' => (string) $canbo['hoten'],
                    'gioitinh' => (string) ($canbo['gioitinh'] ?? ''),
                    'phongban' => (string) ($canbo['phongban'] ?? ''),
                    'chucdanh' => $chucDanhStr,
                    'ma_i' => strtoupper(trim((string) ($canbo['ma_i'] ?? 'A'))),
                    'mien' => AuthMiddleware::resolveMien((string) ($canbo['phongban'] ?? ''), (string) ($canbo['ma_i'] ?? 'A')),
                    'abc' => (string) ($canbo['abc'] ?? ''),
                    'level' => (int) $canbo['level'],
                    'quyenpd' => $quyenpd,
                    'quyenxl' => (int) ($canbo['quyenxl'] ?? 0) === 1,
                    'can_approve_stop_resume' => $canApproveStopResume,
                    'can_delegate' => !empty($rbacContext['grantable_delegation_packages']),
                    'grantable_delegation_packages' => $rbacContext['grantable_delegation_packages'],
                    'active_delegations_received' => $rbacContext['active_delegations_received'],
                    'must_change_password' => $mustChange,
                    'totp_enabled' => $totpEnabled,
                    'require_2fa_by_role' => !empty($rbacContext['require_2fa_by_role']),
                    'must_setup_2fa' => !empty($rbacContext['require_2fa_by_role']) && !$totpEnabled,
                ],
                'roles' => $rbacContext['roles'],
                'permissions' => $rbacContext['permissions'],
                'data_scope' => $rbacContext['data_scope'],
                'allowed_regions' => $rbacContext['allowed_regions'],
                'csrf_token' => $_SESSION['csrf_token'],
                'config' => $this->loadPublicConfig(),
            ],
        ];
    }

    /**
     * @param array<string, mixed> $user
     * @return array<string, mixed>
     */
    public function getMePayload(array $user): array
    {
        return [
            'user' => [
                'id' => $user['id'],
                'email' => $user['email'],
                'hoten' => $user['hoten'],
                'gioitinh' => $user['gioitinh'],
                'phongban' => $user['phongban'],
                'chucdanh' => $user['chucdanh'],
                'ma_i' => $user['ma_i'],
                'mien' => $user['mien'],
                'abc' => $user['abc'],
                'level' => $user['level'],
                'quyenpd' => (bool) ($user['quyenpd'] ?? false),
                'quyenxl' => (bool) ($user['quyenxl'] ?? false),
                'can_approve_stop_resume' => (bool) ($user['can_approve_stop_resume'] ?? false),
                'can_delegate' => (bool) ($user['can_delegate'] ?? false),
                'grantable_delegation_packages' => $user['grantable_delegation_packages'] ?? [],
                'active_delegations_received' => $user['active_delegations_received'] ?? [],
                'must_change_password' => $user['must_change_password'],
                'totp_enabled' => (bool) ($user['totp_enabled'] ?? false),
                'require_2fa_by_role' => (bool) ($user['require_2fa_by_role'] ?? false),
                'must_setup_2fa' => (bool) ($user['must_setup_2fa'] ?? false),
            ],
            'roles' => $user['roles'],
            'permissions' => $user['permissions'],
            'data_scope' => $user['data_scope'],
            'allowed_regions' => $user['allowed_regions'],
            'csrf_token' => AuthMiddleware::ensureCsrfToken(),
            'config' => $this->loadPublicConfig(),
        ];
    }

    /**
     * @param array<string, mixed> $user
     * @return array{ok: bool, status?: int, code?: string, message?: string}
     */
    public function changePassword(array $user, string $currentPassword, string $newPassword, string $confirmPassword, Request $request): array
    {
        if ($currentPassword === '' || $newPassword === '' || $confirmPassword === '') {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'VALIDATION_ERROR',
                'message' => 'Vui lòng nhập đầy đủ mật khẩu hiện tại, mật khẩu mới và xác nhận mật khẩu.',
            ];
        }

        if ($newPassword !== $confirmPassword) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'PASSWORD_MISMATCH',
                'message' => 'Xác nhận mật khẩu mới không khớp.',
            ];
        }

        if (mb_strlen($newPassword, 'UTF-8') < 6) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'PASSWORD_TOO_SHORT',
                'message' => 'Mật khẩu mới phải có ít nhất 6 ký tự.',
            ];
        }

        /** @var array<int, string> $defaultPasswords */
        $defaultPasswords = (array) Config::get('security.default_passwords', ['Pcn@12345', 'cnhq@12345']);
        foreach ($defaultPasswords as $def) {
            if ($newPassword === $def) {
                return [
                    'ok' => false,
                    'status' => 422,
                    'code' => 'DEFAULT_PASSWORD_FORBIDDEN',
                    'message' => 'Không được đặt lại mật khẩu mới trùng với mật khẩu mặc định của hệ thống.',
                ];
            }
        }

        $canboId = (int) $user['id'];
        $stmt = $this->pdo->prepare('SELECT password FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $canboId]);
        $storedHash = strtolower(trim((string) $stmt->fetchColumn()));

        if ($storedHash === '' || !hash_equals($storedHash, md5($currentPassword))) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'INVALID_CURRENT_PASSWORD',
                'message' => 'Mật khẩu hiện tại không đúng.',
            ];
        }

        $newHash = md5($newPassword);
        if (hash_equals($storedHash, $newHash)) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'PASSWORD_UNCHANGED',
                'message' => 'Mật khẩu mới phải khác mật khẩu hiện tại.',
            ];
        }

        Database::transaction(static function (PDO $pdo) use ($canboId, $newHash): void {
            $upd = $pdo->prepare('UPDATE tblcanbo SET password = :hash WHERE id = :id');
            $upd->execute([':hash' => $newHash, ':id' => $canboId]);

            $updMeta = $pdo->prepare(
                'INSERT INTO sys_user_auth (canbo_id, must_change_password, password_changed_at)
                 VALUES (:id, 0, NOW())
                 ON DUPLICATE KEY UPDATE must_change_password = 0, password_changed_at = NOW()'
            );
            $updMeta->execute([':id' => $canboId]);
        });

        $this->writeLegacyLog((string) $user['email'], 'Đổi mật khẩu tài khoản trên Web App', 'tblcanbo', $request->ip());

        return ['ok' => true];
    }

    /** @param array<string, mixed> $user */
    public function logout(array $user, Request $request): void
    {
        $canboId = (int) ($user['id'] ?? 0);
        if ($canboId > 0) {
            try {
                $this->pdo->prepare('UPDATE sys_user_auth SET active_session_token = NULL, last_activity_at = NULL WHERE canbo_id = :id')
                    ->execute([':id' => $canboId]);
            } catch (\Throwable) {
            }
        }
        $this->writeLegacyLog((string) ($user['email'] ?? ''), 'Đăng xuất Web App', 'tblcanbo', $request->ip());
        AuthMiddleware::destroySession();
    }

    /** @return array<string, mixed> */
    public function get2faStatus(array $user): array
    {
        $canboId = (int) ($user['id'] ?? 0);
        $meta = $this->ensureUserAuthRow($canboId);
        $schemaReady = array_key_exists('totp_enabled', $meta);
        $syncInfo = TotpService::syncClockOffsetIfNeeded($this->pdo, false);

        return [
            'schema_ready' => $schemaReady,
            'totp_enabled' => ((int) ($meta['totp_enabled'] ?? 0) === 1),
            'totp_enabled_at' => $meta['totp_enabled_at'] ?? null,
            'require_2fa_by_role' => (bool) ($user['require_2fa_by_role'] ?? false),
            'must_setup_2fa' => (bool) ($user['require_2fa_by_role'] ?? false) && ((int) ($meta['totp_enabled'] ?? 0) !== 1),
            'backup_codes_remaining' => TotpService::countBackupCodes(isset($meta['totp_backup_codes']) ? (string) $meta['totp_backup_codes'] : null),
            'clock_offset_sec' => (int) ($syncInfo['offset'] ?? 0),
            'clock_synced_at' => (string) ($syncInfo['synced_at'] ?? ''),
            'internet_reachable' => (bool) ($syncInfo['internet_reachable'] ?? false),
        ];
    }

    /** @return array{ok: bool, status?: int, code?: string, message?: string, data?: array<string, mixed>} */
    public function setup2fa(array $user, bool $forceSync = false): array
    {
        $canboId = (int) ($user['id'] ?? 0);
        $meta = $this->ensureUserAuthRow($canboId);
        if (!array_key_exists('totp_enabled', $meta)) {
            return [
                'ok' => false,
                'status' => 500,
                'code' => 'MIGRATION_REQUIRED',
                'message' => 'Hệ thống chưa chạy script SQL nâng cấp 2FA (08_totp_2fa.sql). Vui lòng liên hệ quản trị viên.',
            ];
        }

        if ((int) ($meta['totp_enabled'] ?? 0) === 1) {
            return [
                'ok' => false,
                'status' => 409,
                'code' => '2FA_ALREADY_ENABLED',
                'message' => 'Tài khoản đã bật Google Authenticator. Nếu muốn đổi khóa mới, hãy tắt 2FA trước hoặc nhờ quản trị viên reset.',
            ];
        }

        AuthMiddleware::bootSession();
        $secret = TotpService::generateSecret(20);
        $_SESSION['pending_totp_secret'] = $secret;
        $_SESSION['pending_totp_user_id'] = $canboId;

        $email = (string) ($user['email'] ?? ('user_' . $canboId));
        $uri = TotpService::buildOtpAuthUri($email, $secret, 'TQC-CNHQ');
        $qrDataUrl = TotpService::renderQrDataUrl($uri);
        $clockSync = TotpService::syncClockOffsetIfNeeded($this->pdo, $forceSync);

        return [
            'ok' => true,
            'data' => [
                'secret' => $secret,
                'otpauth_uri' => $uri,
                'qr_data_url' => $qrDataUrl,
                'issuer' => 'TQC-CNHQ',
                'account_name' => $email,
                'clock_offset_sec' => (int) ($clockSync['offset'] ?? 0),
                'clock_synced_at' => (string) ($clockSync['synced_at'] ?? ''),
                'internet_reachable' => (bool) ($clockSync['internet_reachable'] ?? false),
            ],
        ];
    }

    /** @return array{ok: bool, status?: int, code?: string, message?: string, data?: array<string, mixed>} */
    public function enable2fa(array $user, string $code, Request $request): array
    {
        $canboId = (int) ($user['id'] ?? 0);
        AuthMiddleware::bootSession();
        $pendingSecret = (string) ($_SESSION['pending_totp_secret'] ?? '');
        $pendingUserId = (int) ($_SESSION['pending_totp_user_id'] ?? 0);

        if ($pendingSecret === '' || $pendingUserId !== $canboId) {
            return [
                'ok' => false,
                'status' => 400,
                'code' => '2FA_SETUP_EXPIRED',
                'message' => 'Phiên khởi tạo mã QR đã hết hạn. Vui lòng tạo lại mã QR mới.',
            ];
        }

        $cleanCode = preg_replace('/\s+/', '', $code) ?? '';
        if (!preg_match('/^\d{6}$/', $cleanCode)) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'VALIDATION_ERROR',
                'message' => 'Vui lòng nhập đủ 6 chữ số từ ứng dụng Google Authenticator.',
            ];
        }

        $clockSync = TotpService::syncClockOffsetIfNeeded($this->pdo, false);
        $verify = TotpService::verifyCode($pendingSecret, $cleanCode, null, (int) ($clockSync['offset'] ?? 0), 2);
        if (!$verify['valid']) {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'INVALID_2FA_CODE',
                'message' => 'Mã 6 số chưa khớp. Hãy kiểm tra đồng hồ trên điện thoại đã đặt tự động theo mạng chưa, hoặc bấm "Đồng bộ giờ Internet".',
            ];
        }

        $backup = TotpService::generateBackupCodes(6);
        $hashesJson = json_encode($backup['hashes'], JSON_UNESCAPED_UNICODE);

        $stmt = $this->pdo->prepare(
            'UPDATE sys_user_auth
             SET totp_secret = :sec,
                 totp_enabled = 1,
                 totp_enabled_at = NOW(),
                 totp_last_step = :step,
                 totp_backup_codes = :codes
             WHERE canbo_id = :id'
        );
        $stmt->execute([
            ':sec' => $pendingSecret,
            ':step' => $verify['step'],
            ':codes' => $hashesJson,
            ':id' => $canboId,
        ]);

        unset($_SESSION['pending_totp_secret'], $_SESSION['pending_totp_user_id']);
        AuditLogService::record($request, 'Người dùng kích hoạt xác thực 2 bước (Google Authenticator)', 'sys_user_auth', $this->pdo);

        return [
            'ok' => true,
            'data' => [
                'totp_enabled' => true,
                'backup_codes' => $backup['plain'],
                'backup_codes_remaining' => count($backup['plain']),
            ],
        ];
    }

    /** @return array{ok: bool, status?: int, code?: string, message?: string} */
    public function disable2fa(array $user, string $password, Request $request): array
    {
        $canboId = (int) ($user['id'] ?? 0);
        if (!empty($user['require_2fa_by_role'])) {
            return [
                'ok' => false,
                'status' => 403,
                'code' => '2FA_REQUIRED_BY_ROLE',
                'message' => 'Nhóm vai trò của bạn đang bắt buộc dùng 2FA nên không thể tự tắt. Nếu mất điện thoại, liên hệ Quản trị viên để reset lại mã QR.',
            ];
        }

        if ($password === '') {
            return [
                'ok' => false,
                'status' => 422,
                'code' => 'VALIDATION_ERROR',
                'message' => 'Vui lòng nhập mật khẩu đăng nhập hiện tại để xác nhận tắt 2FA.',
            ];
        }

        $stmt = $this->pdo->prepare('SELECT password FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $canboId]);
        $row = $stmt->fetch();
        $storedHash = strtolower(trim((string) ($row['password'] ?? '')));
        if ($storedHash === '' || !hash_equals($storedHash, md5($password))) {
            return [
                'ok' => false,
                'status' => 401,
                'code' => 'INVALID_PASSWORD',
                'message' => 'Mật khẩu xác nhận không chính xác.',
            ];
        }

        $this->pdo->prepare(
            'UPDATE sys_user_auth
             SET totp_secret = NULL,
                 totp_enabled = 0,
                 totp_enabled_at = NULL,
                 totp_last_step = NULL,
                 totp_backup_codes = NULL
             WHERE canbo_id = :id'
        )->execute([':id' => $canboId]);

        AuditLogService::record($request, 'Người dùng tắt xác thực 2 bước (Google Authenticator)', 'sys_user_auth', $this->pdo);

        return ['ok' => true];
    }

    /** @return array<string, mixed> */
    public function sync2faClock(): array
    {
        return TotpService::syncClockOffsetIfNeeded($this->pdo, true);
    }

    /** @return array<string, mixed> */
    private function ensureUserAuthRow(int $canboId): array
    {
        $ins = $this->pdo->prepare('INSERT IGNORE INTO sys_user_auth (canbo_id) VALUES (:id)');
        $ins->execute([':id' => $canboId]);

        $stmt = $this->pdo->prepare('SELECT * FROM sys_user_auth WHERE canbo_id = :id LIMIT 1');
        $stmt->execute([':id' => $canboId]);
        $row = $stmt->fetch();

        return is_array($row) ? $row : [];
    }

    /**
     * Ghi nhận đăng nhập sai theo bậc lũy tiến kiểu Apple:
     * - 5 lần -> khóa 5 phút
     * - 10 lần -> khóa 20 phút
     * - >= 15 lần -> khóa 60 phút
     *
     * @return array{failed_attempts: int, locked_minutes: int, hint: string}
     */
    private function recordFailedLogin(int $canboId, int $currentFailed): array
    {
        $tiers = Config::get('security.lockout_tiers');
        if (!is_array($tiers) || empty($tiers)) {
            $tiers = [5 => 5, 10 => 20, 15 => 60];
        }
        ksort($tiers, SORT_NUMERIC);

        $nextFailed = max(0, $currentFailed) + 1;
        $lockMinutes = 0;

        $highestThreshold = (int) array_key_last($tiers);
        $highestMinutes = (int) ($tiers[$highestThreshold] ?? 60);

        if (isset($tiers[$nextFailed])) {
            $lockMinutes = (int) $tiers[$nextFailed];
        } elseif ($nextFailed >= $highestThreshold && $highestThreshold > 0) {
            $lockMinutes = $highestMinutes;
        }

        if ($lockMinutes > 0) {
            $stmt = $this->pdo->prepare(
                'UPDATE sys_user_auth
                 SET failed_attempts = :cnt,
                     locked_until = DATE_ADD(NOW(), INTERVAL :mins MINUTE)
                 WHERE canbo_id = :id'
            );
            $stmt->execute([':cnt' => $nextFailed, ':mins' => $lockMinutes, ':id' => $canboId]);

            return [
                'failed_attempts' => $nextFailed,
                'locked_minutes' => $lockMinutes,
                'hint' => sprintf('Tạm khóa %d phút', $lockMinutes),
            ];
        }

        // Xóa mốc locked_until cũ (nếu vừa hết hạn khóa ở bậc trước) và cập nhật số lần sai
        $stmt = $this->pdo->prepare(
            'UPDATE sys_user_auth
             SET failed_attempts = :cnt,
                 locked_until = NULL
             WHERE canbo_id = :id'
        );
        $stmt->execute([':cnt' => $nextFailed, ':id' => $canboId]);

        $nextThreshold = null;
        $nextMinutes = 0;
        foreach ($tiers as $th => $mins) {
            if ((int) $th > $nextFailed) {
                $nextThreshold = (int) $th;
                $nextMinutes = (int) $mins;
                break;
            }
        }

        $hint = $nextThreshold !== null
            ? sprintf('Sai %d/%d lần — còn %d lần trước khi tạm khóa %d phút', $nextFailed, $nextThreshold, $nextThreshold - $nextFailed, $nextMinutes)
            : sprintf('Sai %d lần', $nextFailed);

        return [
            'failed_attempts' => $nextFailed,
            'locked_minutes' => 0,
            'hint' => $hint,
        ];
    }

    private function writeLegacyLog(string $email, string $action, string $table, string $ip): void
    {
        try {
            $stmt = $this->pdo->prepare(
                'INSERT INTO cnhq_audit_logs (emaillogin, action, bang, version, biosserial)
                 VALUES (:email, :action, :bang, :ver, :ip)'
            );
            $stmt->execute([
                ':email' => $email,
                ':action' => $action,
                ':bang' => $table,
                ':ver' => (string) Config::get('app.version', '4.0.0-web'),
                ':ip' => 'WEB:' . $ip,
            ]);
        } catch (\Throwable) {
            // Không làm gián đoạn đăng nhập nếu bảng cnhq_audit_logs gặp lỗi không nghiêm trọng
        }
    }

    /** @return array<string, mixed> */
    private function loadPublicConfig(): array
    {
        $result = [
            'comments' => [
                'them_y_kien' => true,
                'sua_y_kien' => false,
                'xoa_y_kien' => false,
            ],
            'active_methods' => ['3', '7'],
        ];

        try {
            $row = $this->pdo->query('SELECT them_y_kien, sua_y_kien, xoa_y_kien FROM tblcauhinh LIMIT 1')->fetch();
            if (is_array($row)) {
                $result['comments'] = [
                    'them_y_kien' => (bool) $row['them_y_kien'],
                    'sua_y_kien' => (bool) $row['sua_y_kien'],
                    'xoa_y_kien' => (bool) $row['xoa_y_kien'],
                ];
            }
        } catch (\Throwable) {
            // Bỏ qua nếu bảng chưa có dữ liệu
        }

        try {
            $stmt = $this->pdo->prepare("SELECT setting_value FROM cnhq_settings WHERE setting_key = 'active_methods' LIMIT 1");
            $stmt->execute();
            $val = $stmt->fetchColumn();
            if (is_string($val)) {
                $decoded = json_decode($val, true);
                if (is_array($decoded)) {
                    $result['active_methods'] = $decoded;
                }
            }
        } catch (\Throwable) {
            // Giữ giá trị mặc định
        }

        return $result;
    }
}
