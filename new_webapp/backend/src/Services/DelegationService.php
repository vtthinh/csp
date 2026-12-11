<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Quản lý Ủy quyền / Trao quyền tạm thời (< 30 ngày) cho Người phân công & Người phê duyệt.
 * - Chỉ người có quyền gốc thật sự (không tính quyền nhận ủy quyền tạm thời) mới được trao quyền.
 * - Tự động hết hạn khi quá `expires_at` hoặc khi người nhận chủ động trả lại quyền,
 *   lưu đầy đủ vào nhật ký hệ thống (cnhq_audit_logs) và thông báo (cnhq_notifications).
 */
final class DelegationService
{
    public const MAX_DAYS = 29; // Nhỏ hơn 30 ngày (< 30)

    /**
     * Danh sách các gói quyền phân công / phê duyệt hỗ trợ ủy quyền tạm thời.
     *
     * @return array<string, array<string, mixed>>
     */
    public static function getPackageDefinitions(): array
    {
        return [
            'ASSIGN' => [
                'key' => 'ASSIGN',
                'label' => 'Phân công xử lý & Đề nghị luân chuyển',
                'description' => 'Giao việc cho NXL/NTĐ, xem hồ sơ trong miền, đề nghị luân chuyển miền.',
                'permissions' => ['dossier.view', 'dossier.assign', 'transfer.request', 'dossier.export_pdg'],
                'grant_quyenpd' => false,
                'min_scope' => 'REGION',
            ],
            'PDNB' => [
                'key' => 'PDNB',
                'label' => 'Phê duyệt nội bộ & Dừng / Tiếp tục xử lý',
                'description' => 'Phê duyệt nội bộ chuyển TĐTT, thu hồi TĐTT, duyệt Dừng / Tiếp tục xử lý.',
                'permissions' => ['dossier.view', 'batch.approve_pdnb', 'batch.revoke_tdtt', 'dossier.stop', 'dossier.resume', 'dossier.export_pdg', 'fee.view', 'fee.export'],
                'grant_quyenpd' => true,
                'min_scope' => 'REGION',
            ],
            'TDTT' => [
                'key' => 'TDTT',
                'label' => 'Thẩm định tập trung & Cấp số GCN / TBP',
                'description' => 'Thẩm định tập trung, phê duyệt cấp số GCN/TBP, thu hồi phê duyệt đã cấp.',
                'permissions' => ['dossier.view', 'batch.approve_tdtt', 'batch.revoke_approval', 'dossier.export_pdg', 'fee.view', 'fee.export', 'report.pending_gcn', 'report.sequence_gaps'],
                'grant_quyenpd' => false,
                'min_scope' => 'ALL',
            ],
            'LDTT' => [
                'key' => 'LDTT',
                'label' => 'Phê duyệt Lãnh đạo Trung tâm (Gia hạn, Luân chuyển, Dừng XL)',
                'description' => 'Duyệt gia hạn deadline, duyệt luân chuyển giữa các miền, duyệt dừng/tiếp tục xử lý.',
                'permissions' => ['dossier.view', 'deadline.approve', 'transfer.approve', 'dossier.stop', 'dossier.resume', 'batch.revoke_approval', 'dossier.export_pdg', 'fee.view', 'fee.export'],
                'grant_quyenpd' => true,
                'min_scope' => 'ALL',
            ],
        ];
    }

    /**
     * Xác định các gói quyền mà bản thân cán bộ ĐƯỢC PHÉP trao cho người khác
     * (chỉ căn cứ vào quyền gốc từ tblcanbo & sys_roles/overrides, KHÔNG cho bắc cầu quyền được ủy quyền).
     *
     * @param array<string, mixed> $canboRow
     * @param array<int, string> $baseRoles
     * @param array<int, string> $basePermissions
     * @return array<int, array<string, mixed>>
     */
    public static function getGrantablePackages(array $canboRow, array $baseRoles, array $basePermissions): array
    {
        $isAdmin = in_array('SUPER_ADMIN', $baseRoles, true);
        $defs = self::getPackageDefinitions();
        $out = [];

        $hasAssign = $isAdmin
            || (int) ($canboRow['quyengv'] ?? 0) === 1
            || in_array('dossier.assign', $basePermissions, true);

        $hasPdnb = $isAdmin
            || (int) ($canboRow['quyenpd'] ?? 0) === 1
            || in_array('batch.approve_pdnb', $basePermissions, true);

        $hasTdtt = $isAdmin
            || (int) ($canboRow['quyentdtt'] ?? 0) === 1
            || in_array('batch.approve_tdtt', $basePermissions, true);

        $hasLdtt = $isAdmin
            || (int) ($canboRow['quyenlc'] ?? 0) === 1
            || in_array('LANH_DAO_TT', $baseRoles, true)
            || in_array('deadline.approve', $basePermissions, true)
            || in_array('transfer.approve', $basePermissions, true);

        if ($hasAssign) {
            $out[] = $defs['ASSIGN'];
        }
        if ($hasPdnb) {
            $out[] = $defs['PDNB'];
        }
        if ($hasTdtt) {
            $out[] = $defs['TDTT'];
        }
        if ($hasLdtt) {
            $out[] = $defs['LDTT'];
        }

        return $out;
    }

    /**
     * Tự động đánh dấu hết hạn các ủy quyền quá hạn và ghi nhận vào cnhq_audit_logs + thông báo.
     */
    public static function expireOverdueDelegations(PDO $pdo): void
    {
        try {
            $stmt = $pdo->query(
                "SELECT id, grantor_id, grantor_name, grantee_id, grantee_name, scope_keys_json, expires_at
                 FROM sys_delegations
                 WHERE status = 'ACTIVE' AND expires_at <= NOW()
                 LIMIT 50"
            );
            $overdue = $stmt->fetchAll();
            if (empty($overdue)) {
                return;
            }

            $upd = $pdo->prepare(
                "UPDATE sys_delegations
                 SET status = 'EXPIRED', ended_at = NOW(), ended_by_name = 'Hệ thống (tự động hết hạn)',
                     end_note = 'Hết thời hạn ủy quyền'
                 WHERE id = :id AND status = 'ACTIVE'"
            );

            $insAudit = $pdo->prepare(
                "INSERT INTO cnhq_audit_logs (nguoi_thuc_hien, hanh_dong, bang_tac_dong, ip_address)
                 VALUES (:user, :action, 'sys_delegations', 'system')"
            );

            foreach ($overdue as $row) {
                $id = (int) $row['id'];
                $upd->execute([':id' => $id]);
                if ($upd->rowCount() <= 0) {
                    continue;
                }
                $scopes = implode(', ', (array) (json_decode((string) $row['scope_keys_json'], true) ?: []));
                $msg = sprintf(
                    'Hết hạn ủy quyền #%d (%s -> %s, gói: %s, hết hạn lúc %s): quyền tự động trở về như cũ.',
                    $id,
                    (string) $row['grantor_name'],
                    (string) $row['grantee_name'],
                    $scopes,
                    (string) $row['expires_at']
                );
                $insAudit->execute([':user' => 'SYSTEM', ':action' => $msg]);

                NotificationService::notifyUsers(
                    $pdo,
                    [(int) $row['grantor_id'], (int) $row['grantee_id']],
                    'DELEGATION_EXPIRED',
                    'Hết hạn ủy quyền tạm thời',
                    $msg,
                    null,
                    null,
                    '/delegations',
                    'system',
                    0,
                    'Hệ thống'
                );
            }
        } catch (\Throwable) {
            // Bỏ qua an toàn nếu bảng sys_delegations chưa cài đặt
        }
    }

    /**
     * Lấy các ủy quyền đang còn hiệu lực mà cán bộ $canboId đang nhận.
     *
     * @return array<int, array<string, mixed>>
     */
    public static function getActiveReceivedDelegations(PDO $pdo, int $canboId): array
    {
        self::expireOverdueDelegations($pdo);

        try {
            $stmt = $pdo->prepare(
                "SELECT id, grantor_id, grantor_name, grantee_id, grantee_name,
                        scope_keys_json, permissions_json, granted_data_scope, granted_regions_json,
                        grant_quyenpd, days, reason, starts_at, expires_at
                 FROM sys_delegations
                 WHERE grantee_id = :gid AND status = 'ACTIVE' AND expires_at > NOW()
                 ORDER BY id DESC"
            );
            $stmt->execute([':gid' => $canboId]);
            $rows = $stmt->fetchAll();
            foreach ($rows as &$r) {
                $r['id'] = (int) $r['id'];
                $r['grantor_id'] = (int) $r['grantor_id'];
                $r['grantee_id'] = (int) $r['grantee_id'];
                $r['days'] = (int) $r['days'];
                $r['grant_quyenpd'] = (int) $r['grant_quyenpd'] === 1;
                $r['scope_keys'] = json_decode((string) ($r['scope_keys_json'] ?? '[]'), true) ?: [];
                $r['permissions'] = json_decode((string) ($r['permissions_json'] ?? '[]'), true) ?: [];
                $r['granted_regions'] = json_decode((string) ($r['granted_regions_json'] ?? '[]'), true) ?: [];
                unset($r['scope_keys_json'], $r['permissions_json'], $r['granted_regions_json']);
            }
            unset($r);
            return $rows;
        } catch (\Throwable) {
            return [];
        }
    }
}
