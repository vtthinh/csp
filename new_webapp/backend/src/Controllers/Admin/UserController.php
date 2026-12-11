<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use PDO;

/**
 * Quản lý Cán bộ (tblcanbo + sys_user_roles + sys_user_permission_overrides + sys_user_auth).
 * - Quản lý đủ 100% 16 cờ quyền + vai trò RBAC (khắc phục lỗi thiếu 8/16 cờ của frmCanbo).
 * - Reset mật khẩu tạo chuỗi ngẫu nhiên bảo mật (MD5 theo cấu hình chốt) và ép đổi ở lần login sau.
 * - Chuyển giao SUPER_ADMIN an toàn có xác nhận mật khẩu hiện tại.
 */
final class UserController
{
    /** @var array<int, string> */
    private const LEGACY_FLAGS = [
        'quyentn', 'quyengv', 'quyenpd', 'quyenkt',
        'quyensp', 'quyenxl', 'quyentd', 'quyenqc',
        'quyeniso', 'quyenseri', 'quyendn', 'quyendvdk',
        'quyenhsx', 'quyencn', 'quyenlc', 'quyentdtt',
    ];

    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $trangthai = trim((string) $request->input('trangthai', ''));

        $where = ['1 = 1'];
        $params = [];

        if ($q !== '') {
            $where[] = '(c.hoten LIKE :q1 OR c.email LIKE :q2 OR c.phongban LIKE :q3 OR c.chucdanh LIKE :q4)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
        }
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C'], true)) {
            $where[] = 'c.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }
        if ($trangthai !== '' && in_array($trangthai, ['Enable', 'Disable'], true)) {
            $where[] = 'c.trangthai = :tt';
            $params[':tt'] = $trangthai;
        }

        $has2faSchema = true;
        try {
            $colCheck = $pdo->query("SHOW COLUMNS FROM sys_user_auth LIKE 'totp_enabled'");
            $has2faSchema = $colCheck !== false && $colCheck->fetch() !== false;
        } catch (\Throwable) {
            $has2faSchema = false;
        }

        $select2faCols = $has2faSchema
            ? ', ua.totp_enabled, ua.totp_enabled_at'
            : ', 0 AS totp_enabled, NULL AS totp_enabled_at';

        $sql = "SELECT c.id, c.ma_i, c.abc, c.hoten, c.gioitinh, c.phongban, c.chucdanh, c.email,
                       c.level, c.autoupdate, c.trangthai,
                       c.quyentn, c.quyengv, c.quyenpd, c.quyenkt, c.quyensp, c.quyenxl, c.quyentd,
                       c.quyenqc, c.quyeniso, c.quyenseri, c.quyendn, c.quyendvdk, c.quyenhsx,
                       c.quyencn, c.quyenlc, c.quyentdtt,
                       ua.must_change_password, ua.last_login_at, ua.last_login_ip, ua.failed_attempts, ua.locked_until{$select2faCols}
                FROM tblcanbo c
                LEFT JOIN sys_user_auth ua ON ua.canbo_id = c.id
                WHERE " . implode(' AND ', $where) . '
                ORDER BY c.level ASC, c.trangthai DESC, c.hoten ASC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $users = $stmt->fetchAll();

        // Nạp roles & overrides cho từng user
        $roleMap = [];
        $roleSelect = $has2faSchema
            ? 'SELECT ur.canbo_id, r.id AS role_id, r.code, r.name, r.require_2fa
               FROM sys_user_roles ur
               INNER JOIN sys_roles r ON r.id = ur.role_id'
            : 'SELECT ur.canbo_id, r.id AS role_id, r.code, r.name, 0 AS require_2fa
               FROM sys_user_roles ur
               INNER JOIN sys_roles r ON r.id = ur.role_id';
        $rRows = $pdo->query($roleSelect)->fetchAll();
        foreach ($rRows as $rr) {
            $cid = (int) $rr['canbo_id'];
            $roleMap[$cid][] = [
                'id' => (int) $rr['role_id'],
                'code' => (string) $rr['code'],
                'name' => (string) $rr['name'],
                'require_2fa' => (bool) ($rr['require_2fa'] ?? false),
            ];
        }

        $ovrMap = [];
        $oRows = $pdo->query(
            'SELECT o.canbo_id, p.id AS permission_id, p.code, o.effect
             FROM sys_user_permission_overrides o
             INNER JOIN sys_permissions p ON p.id = o.permission_id'
        )->fetchAll();
        foreach ($oRows as $or) {
            $cid = (int) $or['canbo_id'];
            $ovrMap[$cid][] = [
                'permission_id' => (int) $or['permission_id'],
                'code' => (string) $or['code'],
                'effect' => (string) $or['effect'],
            ];
        }

        foreach ($users as &$u) {
            $cid = (int) $u['id'];
            $u['id'] = $cid;
            $u['level'] = (int) $u['level'];
            $u['autoupdate'] = (bool) $u['autoupdate'];
            $u['must_change_password'] = (bool) ($u['must_change_password'] ?? false);
            $u['failed_attempts'] = (int) ($u['failed_attempts'] ?? 0);
            $u['is_locked'] = !empty($u['locked_until']) && strtotime((string) $u['locked_until']) > time();
            $u['totp_enabled'] = (bool) ($u['totp_enabled'] ?? false);
            foreach (self::LEGACY_FLAGS as $flag) {
                $u[$flag] = (bool) $u[$flag];
            }
            $u['roles'] = $roleMap[$cid] ?? [];
            $u['role_ids'] = array_map(static fn (array $r): int => $r['id'], $u['roles']);
            $u['require_2fa_by_role'] = false;
            foreach ($u['roles'] as $rl) {
                if (!empty($rl['require_2fa'])) {
                    $u['require_2fa_by_role'] = true;
                    break;
                }
            }
            $u['overrides'] = $ovrMap[$cid] ?? [];
        }
        unset($u);

        $allRoles = $has2faSchema
            ? $pdo->query('SELECT id, code, name, default_data_scope, require_2fa FROM sys_roles ORDER BY id ASC')->fetchAll()
            : $pdo->query('SELECT id, code, name, default_data_scope, 0 AS require_2fa FROM sys_roles ORDER BY id ASC')->fetchAll();
        foreach ($allRoles as &$ar) {
            $ar['id'] = (int) $ar['id'];
            $ar['require_2fa'] = (bool) ($ar['require_2fa'] ?? false);
        }
        unset($ar);

        Response::ok([
            'items' => $users,
            'roles' => $allRoles,
        ]);
    }

    public function store(Request $request): void
    {
        $hoten = trim((string) $request->input('hoten', ''));
        $email = trim((string) $request->input('email', ''));
        $phongban = trim((string) $request->input('phongban', ''));
        $chucdanh = trim((string) $request->input('chucdanh', 'Chuyên viên'));
        $gioitinh = trim((string) $request->input('gioitinh', 'Nam'));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $abc = trim((string) $request->input('abc', ''));
        $trangthai = trim((string) $request->input('trangthai', 'Enable'));

        if ($hoten === '' || $email === '' || !filter_var($email, FILTER_VALIDATE_EMAIL)) {
            Response::error('VALIDATION_ERROR', 'Họ tên và địa chỉ email hợp lệ là bắt buộc.', 422);
        }
        if ($phongban === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập phòng ban / chi nhánh.', 422);
        }
        if ($maI === '') {
            $maI = $this->inferMaIFromPhongBan($phongban);
        }
        if (!in_array($trangthai, ['Enable', 'Disable'], true)) {
            $trangthai = 'Enable';
        }

        $pdo = Database::pdo();
        $dup = $pdo->prepare('SELECT id FROM tblcanbo WHERE LOWER(email) = LOWER(:email) LIMIT 1');
        $dup->execute([':email' => $email]);
        if ($dup->fetchColumn()) {
            Response::error('DUPLICATE_EMAIL', 'Email này đã tồn tại trong danh sách cán bộ.', 409);
        }

        $tempPassword = $this->generateRandomPassword(10);
        $md5Pass = md5($tempPassword);
        /** @var array<int, int> $roleIds */
        $roleIds = array_values(array_unique(array_map('intval', (array) $request->input('role_ids', []))));
        $actorId = (int) ($request->user['id'] ?? 0);

        $newId = Database::transaction(function (PDO $db) use (
            $request, $hoten, $email, $phongban, $chucdanh, $gioitinh,
            $maI, $abc, $trangthai, $md5Pass, $roleIds, $actorId
        ): int {
            $flagCols = implode(', ', self::LEGACY_FLAGS);
            $flagPlaceholders = implode(', ', array_map(static fn (string $f): string => ':' . $f, self::LEGACY_FLAGS));

            $sql = "INSERT INTO tblcanbo (
                        ma_i, abc, hoten, gioitinh, phongban, chucdanh, email, password, level, trangthai, {$flagCols}
                    ) VALUES (
                        :ma_i, :abc, :hoten, :gioitinh, :phongban, :chucdanh, :email, :pass, :level, :tt, {$flagPlaceholders}
                    )";

            $isSuperAdmin = $this->hasSuperAdminRole($db, $roleIds);
            $params = [
                ':ma_i' => $maI,
                ':abc' => $abc !== '' ? $abc : null,
                ':hoten' => $hoten,
                ':gioitinh' => $gioitinh,
                ':phongban' => $phongban,
                ':chucdanh' => $chucdanh,
                ':email' => $email,
                ':pass' => $md5Pass,
                ':level' => $isSuperAdmin ? 0 : 5,
                ':tt' => $trangthai,
            ];
            foreach (self::LEGACY_FLAGS as $flag) {
                $params[':' . $flag] = $request->input($flag) ? 1 : 0;
            }

            $stmt = $db->prepare($sql);
            $stmt->execute($params);
            $canboId = (int) $db->lastInsertId();

            $insAuth = $db->prepare('INSERT INTO sys_user_auth (canbo_id, must_change_password) VALUES (:id, 1)');
            $insAuth->execute([':id' => $canboId]);

            $this->saveUserRoles($db, $canboId, $roleIds, $actorId);
            AuditLogService::record($request, sprintf('Thêm mới cán bộ: %s (%s)', $hoten, $email), 'tblcanbo', $db);

            return $canboId;
        });

        Response::ok([
            'id' => $newId,
            'temporary_password' => $tempPassword,
            'message' => 'Đã tạo tài khoản cán bộ thành công. Mật khẩu tạm sẽ bắt buộc đổi ở lần đăng nhập đầu tiên.',
        ], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT * FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $existing = $stmt->fetch();
        if (!$existing) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }

        $hoten = trim((string) $request->input('hoten', (string) $existing['hoten']));
        $email = trim((string) $request->input('email', (string) $existing['email']));
        $phongban = trim((string) $request->input('phongban', (string) $existing['phongban']));
        $chucdanh = trim((string) $request->input('chucdanh', (string) $existing['chucdanh']));
        $gioitinh = trim((string) $request->input('gioitinh', (string) ($existing['gioitinh'] ?? 'Nam')));
        $maI = strtoupper(trim((string) $request->input('ma_i', (string) ($existing['ma_i'] ?? 'A'))));
        $abc = trim((string) $request->input('abc', (string) ($existing['abc'] ?? '')));
        $trangthai = trim((string) $request->input('trangthai', (string) $existing['trangthai']));

        if ($hoten === '' || $email === '' || !filter_var($email, FILTER_VALIDATE_EMAIL)) {
            Response::error('VALIDATION_ERROR', 'Họ tên và email hợp lệ là bắt buộc.', 422);
        }

        $dup = $pdo->prepare('SELECT id FROM tblcanbo WHERE LOWER(email) = LOWER(:email) AND id <> :id LIMIT 1');
        $dup->execute([':email' => $email, ':id' => $id]);
        if ($dup->fetchColumn()) {
            Response::error('DUPLICATE_EMAIL', 'Email này đã được sử dụng bởi cán bộ khác.', 409);
        }

        $hasRoleIds = array_key_exists('role_ids', $request->body);
        /** @var array<int, int> $roleIds */
        $roleIds = $hasRoleIds ? array_values(array_unique(array_map('intval', (array) $request->input('role_ids', [])))) : [];
        $actorId = (int) ($request->user['id'] ?? 0);

        // Chống tự khóa tài khoản của chính mình hoặc gỡ SUPER_ADMIN cuối cùng
        if ($id === $actorId && strcasecmp($trangthai, 'Disable') === 0) {
            Response::error('CANNOT_DISABLE_SELF', 'Không thể tự vô hiệu hóa tài khoản đang đăng nhập.', 422);
        }

        Database::transaction(function (PDO $db) use (
            $request, $id, $existing, $hoten, $email, $phongban, $chucdanh, $gioitinh,
            $maI, $abc, $trangthai, $hasRoleIds, $roleIds, $actorId
        ): void {
            $newLevel = (int) $existing['level'];
            if ($hasRoleIds) {
                $willBeSuper = $this->hasSuperAdminRole($db, $roleIds);
                if (!$willBeSuper && (int) $existing['level'] === 0) {
                    $superCount = (int) $db->query("SELECT COUNT(*) FROM tblcanbo WHERE level = 0 AND trangthai = 'Enable'")->fetchColumn();
                    if ($superCount <= 1) {
                        Response::error('LAST_SUPER_ADMIN', 'Hệ thống phải còn ít nhất một tài khoản SUPER_ADMIN đang hoạt động.', 422);
                    }
                }
                $newLevel = $willBeSuper ? 0 : 5;
            }

            $setParts = [
                'ma_i = :ma_i',
                'abc = :abc',
                'hoten = :hoten',
                'gioitinh = :gioitinh',
                'phongban = :phongban',
                'chucdanh = :chucdanh',
                'email = :email',
                'level = :level',
                'trangthai = :tt',
            ];
            $params = [
                ':ma_i' => $maI !== '' ? $maI : $this->inferMaIFromPhongBan($phongban),
                ':abc' => $abc !== '' ? $abc : null,
                ':hoten' => $hoten,
                ':gioitinh' => $gioitinh,
                ':phongban' => $phongban,
                ':chucdanh' => $chucdanh,
                ':email' => $email,
                ':level' => $newLevel,
                ':tt' => in_array($trangthai, ['Enable', 'Disable'], true) ? $trangthai : 'Enable',
                ':id' => $id,
            ];

            foreach (self::LEGACY_FLAGS as $flag) {
                if (array_key_exists($flag, $request->body)) {
                    $setParts[] = "{$flag} = :{$flag}";
                    $params[':' . $flag] = $request->input($flag) ? 1 : 0;
                }
            }

            $upd = $db->prepare('UPDATE tblcanbo SET ' . implode(', ', $setParts) . ' WHERE id = :id');
            $upd->execute($params);

            if ($hasRoleIds) {
                $this->saveUserRoles($db, $id, $roleIds, $actorId);
            }

            AuditLogService::record($request, sprintf('Cập nhật thông tin & quyền cán bộ #%d: %s (%s)', $id, $hoten, $email), 'tblcanbo', $db);
        });

        Response::ok(['message' => 'Đã cập nhật thông tin cán bộ thành công.']);
    }

    public function resetPassword(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, hoten, email FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $target = $stmt->fetch();
        if (!$target) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }

        $newPassword = $this->generateRandomPassword(10);
        $md5Hash = md5($newPassword);

        Database::transaction(static function (PDO $db) use ($request, $id, $target, $md5Hash): void {
            $upd = $db->prepare('UPDATE tblcanbo SET password = :p WHERE id = :id');
            $upd->execute([':p' => $md5Hash, ':id' => $id]);

            $updAuth = $db->prepare(
                'INSERT INTO sys_user_auth (canbo_id, must_change_password, failed_attempts, locked_until)
                 VALUES (:id, 1, 0, NULL)
                 ON DUPLICATE KEY UPDATE must_change_password = 1, failed_attempts = 0, locked_until = NULL'
            );
            $updAuth->execute([':id' => $id]);

            AuditLogService::record($request, sprintf('Reset mật khẩu ngẫu nhiên cho cán bộ #%d (%s)', $id, (string) $target['email']), 'tblcanbo', $db);
        });

        Response::ok([
            'temporary_password' => $newPassword,
            'message' => 'Đã reset mật khẩu ngẫu nhiên thành công. Vui lòng gửi mật khẩu tạm cho cán bộ (bắt buộc đổi khi đăng nhập).',
        ]);
    }

    public function reset2fa(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $colCheck = $pdo->query("SHOW COLUMNS FROM sys_user_auth LIKE 'totp_enabled'");
        if ($colCheck === false || $colCheck->fetch() === false) {
            Response::error('MIGRATION_REQUIRED', 'Chưa chạy file 08_totp_2fa.sql. Vui lòng chạy install_schema.php trước.', 500);
        }

        $stmt = $pdo->prepare('SELECT id, hoten, email FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $target = $stmt->fetch();
        if (!$target) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $target): void {
            $db->prepare(
                'INSERT INTO sys_user_auth (canbo_id, totp_secret, totp_enabled, totp_enabled_at, totp_last_step, totp_backup_codes)
                 VALUES (:id, NULL, 0, NULL, NULL, NULL)
                 ON DUPLICATE KEY UPDATE
                   totp_secret = NULL,
                   totp_enabled = 0,
                   totp_enabled_at = NULL,
                   totp_last_step = NULL,
                   totp_backup_codes = NULL'
            )->execute([':id' => $id]);

            AuditLogService::record(
                $request,
                sprintf('Reset Google Authenticator (2FA) cho cán bộ #%d: %s (%s)', $id, (string) $target['hoten'], (string) $target['email']),
                'sys_user_auth',
                $db
            );
        });

        Response::ok([
            'message' => sprintf('Đã reset Google Authenticator (2FA) cho %s. Cán bộ có thể đăng nhập bằng mật khẩu (hoặc quét lại mã QR mới nếu nhóm bắt buộc 2FA).', (string) $target['hoten']),
        ]);
    }

    public function unlock(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, hoten, email FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $target = $stmt->fetch();
        if (!$target) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $target): void {
            $db->prepare(
                'INSERT INTO sys_user_auth (canbo_id, failed_attempts, locked_until)
                 VALUES (:id, 0, NULL)
                 ON DUPLICATE KEY UPDATE failed_attempts = 0, locked_until = NULL'
            )->execute([':id' => $id]);

            AuditLogService::record(
                $request,
                sprintf('Mở khóa đăng nhập cho cán bộ #%d: %s (%s)', $id, (string) $target['hoten'], (string) $target['email']),
                'sys_user_auth',
                $db
            );
        });

        Response::ok([
            'message' => sprintf('Đã mở khóa đăng nhập cho cán bộ %s.', (string) $target['hoten']),
        ]);
    }

    public function transferSuperAdmin(Request $request): void
    {
        $targetId = (int) $request->input('target_user_id', 0);
        $confirmPassword = (string) $request->input('current_password', '');
        $actorId = (int) ($request->user['id'] ?? 0);

        if ($targetId <= 0 || $targetId === $actorId) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn cán bộ khác để chuyển giao quyền SUPER_ADMIN.', 422);
        }
        if ($confirmPassword === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập mật khẩu hiện tại của bạn để xác nhận chuyển giao.', 422);
        }

        $pdo = Database::pdo();
        $actorStmt = $pdo->prepare('SELECT id, hoten, email, password, level FROM tblcanbo WHERE id = :id LIMIT 1');
        $actorStmt->execute([':id' => $actorId]);
        $actor = $actorStmt->fetch();

        if (!$actor || !hash_equals(strtolower((string) $actor['password']), md5($confirmPassword))) {
            Response::error('INVALID_PASSWORD', 'Mật khẩu xác nhận không chính xác.', 422);
        }

        $targetStmt = $pdo->prepare("SELECT id, hoten, email, trangthai FROM tblcanbo WHERE id = :id LIMIT 1");
        $targetStmt->execute([':id' => $targetId]);
        $target = $targetStmt->fetch();
        if (!$target || strcasecmp((string) $target['trangthai'], 'Enable') !== 0) {
            Response::error('INVALID_TARGET', 'Tài khoản nhận chuyển giao không tồn tại hoặc đang bị khóa.', 422);
        }

        Database::transaction(static function (PDO $db) use ($request, $actorId, $targetId, $actor, $target): void {
            $superRoleId = (int) $db->query("SELECT id FROM sys_roles WHERE code = 'SUPER_ADMIN' LIMIT 1")->fetchColumn();

            $db->prepare('UPDATE tblcanbo SET level = 5 WHERE id = :id')->execute([':id' => $actorId]);
            $db->prepare('UPDATE tblcanbo SET level = 0 WHERE id = :id')->execute([':id' => $targetId]);

            if ($superRoleId > 0) {
                $db->prepare('DELETE FROM sys_user_roles WHERE canbo_id = :cid AND role_id = :rid')
                    ->execute([':cid' => $actorId, ':rid' => $superRoleId]);
                $db->prepare('INSERT IGNORE INTO sys_user_roles (canbo_id, role_id, assigned_by) VALUES (:cid, :rid, :by)')
                    ->execute([':cid' => $targetId, ':rid' => $superRoleId, ':by' => $actorId]);
            }

            AuditLogService::record(
                $request,
                sprintf('Chuyển giao quyền SUPER_ADMIN từ %s (#%d) sang %s (#%d)', (string) $actor['email'], $actorId, (string) $target['email'], $targetId),
                'tblcanbo',
                $db
            );
        });

        Response::ok(['message' => 'Đã chuyển giao quyền SUPER_ADMIN thành công. Vui lòng tải lại phiên làm việc.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $actorId = (int) ($request->user['id'] ?? 0);

        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }
        if ($id === $actorId) {
            Response::error('CANNOT_DELETE_SELF', 'Không thể xóa tài khoản đang đăng nhập.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, hoten, email, level FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $target = $stmt->fetch();
        if (!$target) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }
        if ((int) $target['level'] === 0) {
            Response::error('CANNOT_DELETE_ADMIN', 'Không thể xóa tài khoản quản trị hệ thống (SUPER_ADMIN).', 422);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $target): void {
            $db->prepare('DELETE FROM sys_user_roles WHERE canbo_id = :id')->execute([':id' => $id]);
            $db->prepare('DELETE FROM sys_user_permission_overrides WHERE canbo_id = :id')->execute([':id' => $id]);
            $db->prepare('DELETE FROM sys_user_auth WHERE canbo_id = :id')->execute([':id' => $id]);
            $db->prepare('DELETE FROM tblcanbo WHERE id = :id')->execute([':id' => $id]);

            AuditLogService::record($request, sprintf('Xóa cán bộ #%d: %s (%s)', $id, (string) $target['hoten'], (string) $target['email']), 'tblcanbo', $db);
        });

        Response::ok(['message' => 'Đã xóa tài khoản cán bộ.']);
    }

    /** @param array<int, int> $roleIds */
    private function hasSuperAdminRole(PDO $db, array $roleIds): bool
    {
        if (empty($roleIds)) {
            return false;
        }
        $placeholders = implode(',', array_fill(0, count($roleIds), '?'));
        $stmt = $db->prepare("SELECT COUNT(*) FROM sys_roles WHERE code = 'SUPER_ADMIN' AND id IN ({$placeholders})");
        $stmt->execute($roleIds);
        return (int) $stmt->fetchColumn() > 0;
    }

    /** @param array<int, int> $roleIds */
    private function saveUserRoles(PDO $db, int $canboId, array $roleIds, int $actorId): void
    {
        $db->prepare('DELETE FROM sys_user_roles WHERE canbo_id = :id')->execute([':id' => $canboId]);
        if (empty($roleIds)) {
            return;
        }
        $ins = $db->prepare('INSERT IGNORE INTO sys_user_roles (canbo_id, role_id, assigned_by) VALUES (:cid, :rid, :by)');
        foreach ($roleIds as $rid) {
            if ($rid > 0) {
                $ins->execute([':cid' => $canboId, ':rid' => $rid, ':by' => $actorId]);
            }
        }
    }

    private function inferMaIFromPhongBan(string $phongban): string
    {
        $pb = mb_strtolower(trim($phongban), 'UTF-8');
        if (str_contains($pb, 'miền nam')) {
            return 'B';
        }
        if (str_contains($pb, 'miền trung')) {
            return 'C';
        }
        return 'A';
    }

    private function generateRandomPassword(int $length = 10): string
    {
        $upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
        $lower = 'abcdefghijkmnopqrstuvwxyz';
        $digits = '23456789';
        $symbols = '@#$%&!';
        $all = $upper . $lower . $digits . $symbols;

        $chars = [
            $upper[random_int(0, strlen($upper) - 1)],
            $lower[random_int(0, strlen($lower) - 1)],
            $digits[random_int(0, strlen($digits) - 1)],
            $symbols[random_int(0, strlen($symbols) - 1)],
        ];
        for ($i = count($chars); $i < $length; $i++) {
            $chars[] = $all[random_int(0, strlen($all) - 1)];
        }
        shuffle($chars);
        return implode('', $chars);
    }
}
