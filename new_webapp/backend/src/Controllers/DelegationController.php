<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\DelegationService;
use App\Services\NotificationService;
use App\Services\RbacService;
use PDO;

/**
 * API Ủy quyền / Trao quyền tạm thời (< 30 ngày) cho Người phân công & Người phê duyệt.
 */
final class DelegationController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        DelegationService::expireOverdueDelegations($pdo);

        $user = $request->user ?? [];
        $uid = (int) ($user['id'] ?? 0);

        $grantable = (array) ($user['grantable_delegation_packages'] ?? []);
        $canDelegate = !empty($grantable);

        // Danh sách cán bộ đang hoạt động để chọn trao quyền (bất kỳ ai trừ chính mình)
        $staffStmt = $pdo->prepare(
            "SELECT id, hoten, email, ma_i, phongban, chucdanh
             FROM tblcanbo
             WHERE trangthai = 'Enable' AND id <> :uid
             ORDER BY hoten ASC"
        );
        $staffStmt->execute([':uid' => $uid]);
        $staff = $staffStmt->fetchAll();
        foreach ($staff as &$s) {
            $s['id'] = (int) $s['id'];
        }
        unset($s);

        // Lịch sử đã trao
        $givenStmt = $pdo->prepare(
            'SELECT * FROM sys_delegations WHERE grantor_id = :uid ORDER BY id DESC LIMIT 50'
        );
        $givenStmt->execute([':uid' => $uid]);
        $given = $this->formatRows($givenStmt->fetchAll());

        // Danh sách được trao (nhận vào)
        $recvStmt = $pdo->prepare(
            'SELECT * FROM sys_delegations WHERE grantee_id = :uid ORDER BY id DESC LIMIT 50'
        );
        $recvStmt->execute([':uid' => $uid]);
        $received = $this->formatRows($recvStmt->fetchAll());

        Response::ok([
            'can_delegate' => $canDelegate,
            'max_days' => DelegationService::MAX_DAYS,
            'grantable_packages' => $grantable,
            'staff' => $staff,
            'given' => $given,
            'received' => $received,
        ]);
    }

    public function store(Request $request): void
    {
        $pdo = Database::pdo();
        $user = $request->user ?? [];
        $grantorId = (int) ($user['id'] ?? 0);
        $grantorName = (string) ($user['hoten'] ?? '');

        $grantable = (array) ($user['grantable_delegation_packages'] ?? []);
        if (empty($grantable)) {
            Response::error(
                'FORBIDDEN',
                'Chỉ người có quyền Phân công hoặc Phê duyệt mới được phép trao quyền tạm thời.',
                403
            );
        }

        $granteeId = (int) $request->input('grantee_id', 0);
        $days = (int) $request->input('days', 0);
        $reason = trim((string) $request->input('reason', ''));
        $rawScopes = (array) $request->input('scope_keys', []);

        if ($granteeId <= 0 || $granteeId === $grantorId) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn cán bộ nhận ủy quyền hợp lệ (khác với bản thân).', 422);
        }
        if ($days < 1 || $days >= 30) {
            Response::error('VALIDATION_ERROR', 'Số ngày ủy quyền phải là số nguyên từ 1 đến nhỏ hơn 30 ngày (tối đa 29 ngày).', 422);
        }
        if ($reason === '') {
            Response::error('VALIDATION_ERROR', 'Bắt buộc nhập nội dung / lý do trao quyền.', 422);
        }
        if (empty($rawScopes)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn ít nhất 1 quyền phân công hoặc phê duyệt để trao.', 422);
        }

        // Chỉ cho phép trao các gói mà người trao thực sự có quyền gốc
        $grantableByKey = [];
        foreach ($grantable as $pkg) {
            $grantableByKey[(string) $pkg['key']] = $pkg;
        }

        $selectedKeys = [];
        $permsMap = [];
        $grantQuyenPd = false;
        $bestScope = 'OWN';
        $scopeRank = ['OWN' => 1, 'REGION' => 2, 'MULTI_REGION' => 3, 'ALL' => 4];

        foreach ($rawScopes as $k) {
            $key = strtoupper(trim((string) $k));
            if (!isset($grantableByKey[$key])) {
                Response::error('FORBIDDEN', "Bạn không sở hữu quyền gốc '{$key}' để trao cho người khác.", 403);
            }
            $pkg = $grantableByKey[$key];
            $selectedKeys[$key] = true;
            foreach ((array) ($pkg['permissions'] ?? []) as $pCode) {
                $permsMap[(string) $pCode] = true;
            }
            if (!empty($pkg['grant_quyenpd'])) {
                $grantQuyenPd = true;
            }
            $minSc = (string) ($pkg['min_scope'] ?? 'REGION');
            if (($scopeRank[$minSc] ?? 0) > ($scopeRank[$bestScope] ?? 0)) {
                $bestScope = $minSc;
            }
        }

        // Lấy thông tin người nhận
        $gStmt = $pdo->prepare("SELECT id, hoten, email, ma_i FROM tblcanbo WHERE id = :id AND trangthai = 'Enable' LIMIT 1");
        $gStmt->execute([':id' => $granteeId]);
        $grantee = $gStmt->fetch();
        if (!$grantee) {
            Response::error('NOT_FOUND', 'Cán bộ được chọn không tồn tại hoặc đang bị khóa.', 404);
        }

        // Phạm vi dữ liệu kế thừa tối đa bằng phạm vi gốc của người trao
        $baseScope = (string) ($user['base_data_scope'] ?? ($user['data_scope'] ?? 'REGION'));
        $grantedScope = ($scopeRank[$baseScope] ?? 2) > ($scopeRank[$bestScope] ?? 2) ? $baseScope : $bestScope;
        if (($scopeRank[$grantedScope] ?? 2) > ($scopeRank[$baseScope] ?? 4) && !in_array('SUPER_ADMIN', (array) ($user['roles'] ?? []), true)) {
            $grantedScope = $baseScope;
        }
        $grantedRegions = array_values(array_unique((array) ($user['base_allowed_regions'] ?? ($user['allowed_regions'] ?? ['A']))));

        $scopeKeys = array_keys($selectedKeys);
        $permsList = array_keys($permsMap);
        $now = new \DateTimeImmutable();
        $expiresAt = $now->modify("+{$days} days")->format('Y-m-d H:i:s');
        $startsAt = $now->format('Y-m-d H:i:s');

        $delegId = Database::transaction(function (PDO $db) use (
            $request,
            $grantorId,
            $grantorName,
            $granteeId,
            $grantee,
            $scopeKeys,
            $permsList,
            $grantedScope,
            $grantedRegions,
            $grantQuyenPd,
            $days,
            $reason,
            $startsAt,
            $expiresAt
        ): int {
            $ins = $db->prepare(
                'INSERT INTO sys_delegations (
                    grantor_id, grantor_name, grantee_id, grantee_name,
                    scope_keys_json, permissions_json, granted_data_scope, granted_regions_json,
                    grant_quyenpd, days, reason, status, starts_at, expires_at
                 ) VALUES (
                    :gor_id, :gor_name, :gee_id, :gee_name,
                    :sk, :perms, :dscope, :regs,
                    :qpd, :days, :reason, \'ACTIVE\', :st, :exp
                 )'
            );
            $ins->execute([
                ':gor_id' => $grantorId,
                ':gor_name' => $grantorName,
                ':gee_id' => $granteeId,
                ':gee_name' => (string) $grantee['hoten'],
                ':sk' => json_encode($scopeKeys, JSON_UNESCAPED_UNICODE),
                ':perms' => json_encode($permsList, JSON_UNESCAPED_UNICODE),
                ':dscope' => $grantedScope,
                ':regs' => json_encode($grantedRegions, JSON_UNESCAPED_UNICODE),
                ':qpd' => $grantQuyenPd ? 1 : 0,
                ':days' => $days,
                ':reason' => $reason,
                ':st' => $startsAt,
                ':exp' => $expiresAt,
            ]);
            $newId = (int) $db->lastInsertId();

            $pkgLabels = [];
            $defs = DelegationService::getPackageDefinitions();
            foreach ($scopeKeys as $k) {
                $pkgLabels[] = (string) ($defs[$k]['label'] ?? $k);
            }
            $logMsg = sprintf(
                'Trao quyền #%d: %s trao [%s] cho %s trong %d ngày (đến %s). Nội dung: %s',
                $newId,
                $grantorName,
                implode('; ', $pkgLabels),
                (string) $grantee['hoten'],
                $days,
                $expiresAt,
                $reason
            );
            AuditLogService::record($request, $logMsg, 'sys_delegations', $db);

            NotificationService::notifyUsers(
                $db,
                [$granteeId],
                'DELEGATION_GRANTED',
                "Bạn được {$grantorName} trao quyền ({$days} ngày)",
                "{$grantorName} đã trao quyền [" . implode(', ', $scopeKeys) . "] cho bạn đến {$expiresAt}. Nội dung: {$reason}",
                null,
                null,
                '/delegations',
                'system',
                $grantorId,
                $grantorName
            );

            return $newId;
        });

        Response::ok([
            'id' => $delegId,
            'expires_at' => $expiresAt,
            'message' => sprintf('Đã trao quyền cho %s trong %d ngày (đến %s).', (string) $grantee['hoten'], $days, $expiresAt),
        ], null, 201);
    }

    /**
     * Người được trao quyền chủ động trả lại quyền trước khi hết hạn.
     */
    public function returnDelegation(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $note = trim((string) $request->input('reason', ''));
        $user = $request->user ?? [];
        $actorId = (int) ($user['id'] ?? 0);
        $actorName = (string) ($user['hoten'] ?? '');

        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID ủy quyền không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        DelegationService::expireOverdueDelegations($pdo);

        $stmt = $pdo->prepare('SELECT * FROM sys_delegations WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy bản ghi ủy quyền.', 404);
        }
        if ((int) $row['grantee_id'] !== $actorId) {
            Response::error('FORBIDDEN', 'Chỉ người được trao quyền mới được chủ động trả lại quyền này.', 403);
        }
        if ((string) $row['status'] !== 'ACTIVE') {
            Response::error('INVALID_STATE', 'Ủy quyền này đã kết thúc trước đó (' . $row['status'] . ').', 409);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $row, $note, $actorId, $actorName): void {
            $db->prepare(
                "UPDATE sys_delegations
                 SET status = 'RETURNED', ended_at = NOW(), ended_by_id = :uid, ended_by_name = :uname, end_note = :note
                 WHERE id = :id AND status = 'ACTIVE'"
            )->execute([
                ':uid' => $actorId,
                ':uname' => $actorName,
                ':note' => $note !== '' ? $note : 'Người được trao chủ động trả lại quyền',
                ':id' => $id,
            ]);

            $scopes = implode(', ', json_decode((string) $row['scope_keys_json'], true) ?: []);
            $msg = sprintf(
                'Trả lại quyền #%d: %s đã chủ động trả lại quyền [%s] cho %s%s. Quyền trở về như cũ.',
                $id,
                $actorName,
                $scopes,
                (string) $row['grantor_name'],
                $note !== '' ? " (Ghi chú: {$note})" : ''
            );
            AuditLogService::record($request, $msg, 'sys_delegations', $db);

            NotificationService::notifyUsers(
                $db,
                [(int) $row['grantor_id']],
                'DELEGATION_RETURNED',
                "{$actorName} đã trả lại quyền ủy quyền",
                $msg,
                null,
                null,
                '/delegations',
                'system',
                $actorId,
                $actorName
            );
        });

        Response::ok(['message' => 'Đã trả lại quyền ủy quyền. Quyền của bạn đã trở về như cũ.']);
    }

    /**
     * Người trao quyền (hoặc SUPER_ADMIN) thu hồi quyền trước khi hết hạn.
     */
    public function revokeDelegation(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $note = trim((string) $request->input('reason', ''));
        $user = $request->user ?? [];
        $actorId = (int) ($user['id'] ?? 0);
        $actorName = (string) ($user['hoten'] ?? '');
        $isAdmin = in_array('SUPER_ADMIN', (array) ($user['roles'] ?? []), true);

        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID ủy quyền không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        DelegationService::expireOverdueDelegations($pdo);

        $stmt = $pdo->prepare('SELECT * FROM sys_delegations WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy bản ghi ủy quyền.', 404);
        }
        if ((int) $row['grantor_id'] !== $actorId && !$isAdmin) {
            Response::error('FORBIDDEN', 'Bạn không có quyền thu hồi ủy quyền của người khác.', 403);
        }
        if ((string) $row['status'] !== 'ACTIVE') {
            Response::error('INVALID_STATE', 'Ủy quyền này không còn hiệu lực (' . $row['status'] . ').', 409);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $row, $note, $actorId, $actorName): void {
            $db->prepare(
                "UPDATE sys_delegations
                 SET status = 'REVOKED', ended_at = NOW(), ended_by_id = :uid, ended_by_name = :uname, end_note = :note
                 WHERE id = :id AND status = 'ACTIVE'"
            )->execute([
                ':uid' => $actorId,
                ':uname' => $actorName,
                ':note' => $note !== '' ? $note : 'Người trao thu hồi trước hạn',
                ':id' => $id,
            ]);

            $scopes = implode(', ', json_decode((string) $row['scope_keys_json'], true) ?: []);
            $msg = sprintf(
                'Thu hồi ủy quyền #%d: %s đã thu hồi quyền [%s] từ %s%s.',
                $id,
                $actorName,
                $scopes,
                (string) $row['grantee_name'],
                $note !== '' ? " (Lý do: {$note})" : ''
            );
            AuditLogService::record($request, $msg, 'sys_delegations', $db);

            NotificationService::notifyUsers(
                $db,
                [(int) $row['grantee_id']],
                'DELEGATION_REVOKED',
                "{$actorName} đã thu hồi quyền ủy quyền",
                $msg,
                null,
                null,
                '/delegations',
                'system',
                $actorId,
                $actorName
            );
        });

        Response::ok(['message' => 'Đã thu hồi ủy quyền trước hạn.']);
    }

    /**
     * @param array<int, array<string, mixed>> $rows
     * @return array<int, array<string, mixed>>
     */
    private function formatRows(array $rows): array
    {
        $defs = DelegationService::getPackageDefinitions();
        foreach ($rows as &$r) {
            $r['id'] = (int) $r['id'];
            $r['grantor_id'] = (int) $r['grantor_id'];
            $r['grantee_id'] = (int) $r['grantee_id'];
            $r['days'] = (int) $r['days'];
            $r['grant_quyenpd'] = (int) $r['grant_quyenpd'] === 1;
            $keys = json_decode((string) ($r['scope_keys_json'] ?? '[]'), true) ?: [];
            $r['scope_keys'] = $keys;
            $r['scope_labels'] = array_map(static fn (string $k): string => (string) ($defs[$k]['label'] ?? $k), $keys);
            $r['permissions'] = json_decode((string) ($r['permissions_json'] ?? '[]'), true) ?: [];
            $r['granted_regions'] = json_decode((string) ($r['granted_regions_json'] ?? '[]'), true) ?: [];
            unset($r['scope_keys_json'], $r['permissions_json'], $r['granted_regions_json']);
        }
        unset($r);
        return $rows;
    }
}
