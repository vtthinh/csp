<?php
declare(strict_types=1);

namespace App\Services;

use App\Core\Database;
use PDO;

/**
 * Quản lý & tính toán hiệu lực phân quyền (Roles + Effective Permissions + Data Scope).
 * Hỗ trợ tự động đồng bộ lần đầu từ 16 cờ của tblcanbo nếu cán bộ chưa có bản ghi trong sys_user_roles.
 */
final class RbacService
{
    private const SCOPE_RANK = [
        'OWN' => 1,
        'REGION' => 2,
        'MULTI_REGION' => 3,
        'ALL' => 4,
    ];

    private PDO $pdo;

    public function __construct(?PDO $pdo = null)
    {
        $this->pdo = $pdo ?? Database::pdo();
    }

    /**
     * @param array<string, mixed> $canboRow
     * @return array{
     *   roles: array<int, string>,
     *   permissions: array<int, string>,
     *   data_scope: string,
     *   allowed_regions: array<int, string>
     * }
     */
    public function getUserAccessContext(int $canboId, array $canboRow): array
    {
        $roleRows = [];
        $hasRequire2faCol = true;
        try {
            $rolesStmt = $this->pdo->prepare(
                'SELECT r.id, r.code, r.default_data_scope, r.require_2fa
                 FROM sys_user_roles ur
                 INNER JOIN sys_roles r ON r.id = ur.role_id
                 WHERE ur.canbo_id = :id'
            );
            $rolesStmt->execute([':id' => $canboId]);
            $roleRows = $rolesStmt->fetchAll();
        } catch (\Throwable) {
            $hasRequire2faCol = false;
            $rolesStmt = $this->pdo->prepare(
                'SELECT r.id, r.code, r.default_data_scope
                 FROM sys_user_roles ur
                 INNER JOIN sys_roles r ON r.id = ur.role_id
                 WHERE ur.canbo_id = :id'
            );
            $rolesStmt->execute([':id' => $canboId]);
            $roleRows = $rolesStmt->fetchAll();
        }

        // Nếu cán bộ mới tạo bên VB.NET chưa đồng bộ vào sys_user_roles -> tự động sync từ 16 cờ tblcanbo
        if (empty($roleRows)) {
            $this->syncSingleUserFromLegacyFlags($canboId);
            $rolesStmt->execute([':id' => $canboId]);
            $roleRows = $rolesStmt->fetchAll();
        }

        $roles = [];
        $bestScope = 'OWN';
        $require2faByRole = false;
        foreach ($roleRows as $row) {
            $roles[] = (string) $row['code'];
            $roleScope = (string) $row['default_data_scope'];
            if ((self::SCOPE_RANK[$roleScope] ?? 0) > (self::SCOPE_RANK[$bestScope] ?? 0)) {
                $bestScope = $roleScope;
            }
            if ($hasRequire2faCol && (int) ($row['require_2fa'] ?? 0) === 1) {
                $require2faByRole = true;
            }
        }

        // Quyền từ các Role
        $permStmt = $this->pdo->prepare(
            'SELECT DISTINCT p.code
             FROM sys_user_roles ur
             INNER JOIN sys_role_permissions rp ON rp.role_id = ur.role_id
             INNER JOIN sys_permissions p ON p.id = rp.permission_id
             WHERE ur.canbo_id = :id'
        );
        $permStmt->execute([':id' => $canboId]);
        $permSet = [];
        foreach ($permStmt->fetchAll(PDO::FETCH_COLUMN) as $code) {
            $permSet[(string) $code] = true;
        }

        // Áp dụng ghi đè đặc thù (ALLOW / DENY) của cá nhân
        $ovrStmt = $this->pdo->prepare(
            'SELECT p.code, o.effect
             FROM sys_user_permission_overrides o
             INNER JOIN sys_permissions p ON p.id = o.permission_id
             WHERE o.canbo_id = :id'
        );
        $ovrStmt->execute([':id' => $canboId]);
        foreach ($ovrStmt->fetchAll() as $ovr) {
            $code = (string) $ovr['code'];
            if ($ovr['effect'] === 'ALLOW') {
                $permSet[$code] = true;
            } elseif ($ovr['effect'] === 'DENY' && !in_array('SUPER_ADMIN', $roles, true)) {
                unset($permSet[$code]);
            }
        }

        // Tính phạm vi vùng miền được phép (abc & ma_i)
        $allowedRegions = $this->parseAllowedRegions(
            (string) ($canboRow['ma_i'] ?? 'A'),
            (string) ($canboRow['abc'] ?? '')
        );

        if ($bestScope === 'REGION' && count($allowedRegions) > 1) {
            $bestScope = 'MULTI_REGION';
        }

        $basePermissions = array_keys($permSet);
        sort($basePermissions);
        $baseScope = $bestScope;
        $baseAllowedRegions = $allowedRegions;

        // Các gói quyền phân công / phê duyệt mà user thực sự sở hữu quyền gốc (để được phép trao quyền)
        $grantablePackages = DelegationService::getGrantablePackages($canboRow, $roles, $basePermissions);

        // Áp dụng Ủy quyền tạm thời (< 30 ngày) đang còn hiệu lực
        $activeDelegations = DelegationService::getActiveReceivedDelegations($this->pdo, $canboId);
        $delegatedQuyenpd = false;
        if (!empty($activeDelegations)) {
            $regionSet = array_fill_keys($allowedRegions, true);
            foreach ($activeDelegations as $dlg) {
                foreach ((array) ($dlg['permissions'] ?? []) as $pCode) {
                    $permSet[(string) $pCode] = true;
                }
                if (!empty($dlg['grant_quyenpd'])) {
                    $delegatedQuyenpd = true;
                }
                $dScope = (string) ($dlg['granted_data_scope'] ?? 'REGION');
                if ((self::SCOPE_RANK[$dScope] ?? 0) > (self::SCOPE_RANK[$bestScope] ?? 0)) {
                    $bestScope = $dScope;
                }
                foreach ((array) ($dlg['granted_regions'] ?? []) as $reg) {
                    $rUpper = strtoupper(trim((string) $reg));
                    if (in_array($rUpper, ['A', 'B', 'C', 'Q'], true)) {
                        $regionSet[$rUpper] = true;
                    }
                }
            }
            $allowedRegions = array_keys($regionSet);
            if ($bestScope === 'REGION' && count($allowedRegions) > 1) {
                $bestScope = 'MULTI_REGION';
            }
        }

        $permissions = array_keys($permSet);
        sort($permissions);

        return [
            'roles' => $roles,
            'permissions' => $permissions,
            'data_scope' => $bestScope,
            'allowed_regions' => $allowedRegions,
            'base_data_scope' => $baseScope,
            'base_allowed_regions' => $baseAllowedRegions,
            'delegated_quyenpd' => $delegatedQuyenpd,
            'grantable_delegation_packages' => $grantablePackages,
            'active_delegations_received' => $activeDelegations,
            'require_2fa_by_role' => $require2faByRole,
        ];
    }

    /**
     * Đồng bộ phân quyền 1 cán bộ từ 16 cờ trong tblcanbo sang sys_* (không sửa tblcanbo).
     */
    public function syncSingleUserFromLegacyFlags(int $canboId): void
    {
        $stmt = $this->pdo->prepare('SELECT * FROM tblcanbo WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $canboId]);
        $c = $stmt->fetch();
        if (!$c) {
            return;
        }

        $roleCodes = [];
        if ((int) $c['level'] === 0) {
            $roleCodes[] = 'SUPER_ADMIN';
        }
        if ((int) $c['quyentn'] === 1) {
            $roleCodes[] = 'TIEP_NHAN';
        }
        if ((int) $c['quyenxl'] === 1) {
            $roleCodes[] = 'CHUYEN_VIEN_XL';
        }
        if ((int) $c['quyentd'] === 1) {
            $roleCodes[] = 'THAM_DINH_NB';
        }
        if ((int) $c['quyengv'] === 1 || (int) $c['quyenpd'] === 1) {
            $roleCodes[] = 'LANH_DAO_DV';
        }
        if ((int) $c['quyentdtt'] === 1) {
            $roleCodes[] = 'THAM_DINH_TT';
        }
        if ((int) $c['quyenlc'] === 1) {
            $roleCodes[] = 'LANH_DAO_TT';
        }
        if ((int) $c['quyenkt'] === 1) {
            $roleCodes[] = 'KE_TOAN';
        }
        if (
            (int) $c['quyendn'] === 1 || (int) $c['quyensp'] === 1 || (int) $c['quyenqc'] === 1 ||
            (int) $c['quyeniso'] === 1 || (int) $c['quyenseri'] === 1 || (int) $c['quyendvdk'] === 1 ||
            (int) $c['quyenhsx'] === 1 || (int) $c['quyencn'] === 1
        ) {
            $roleCodes[] = 'QUAN_LY_DM';
        }

        $insRole = $this->pdo->prepare(
            'INSERT IGNORE INTO sys_user_roles (canbo_id, role_id)
             SELECT :cid, id FROM sys_roles WHERE code = :code'
        );
        foreach ($roleCodes as $code) {
            $insRole->execute([':cid' => $canboId, ':code' => $code]);
        }

        $flagMap = [
            'quyendn' => ['catalog.dn.edit', 'catalog.dn.delete', 'catalog.dn.approve'],
            'quyencn' => ['catalog.dn.issue_code'],
            'quyensp' => ['catalog.product.edit', 'catalog.product.delete', 'catalog.product.approve'],
            'quyenqc' => ['catalog.qcvn.create', 'catalog.qcvn.edit', 'catalog.qcvn.delete'],
            'quyeniso' => ['catalog.iso.edit', 'catalog.iso.delete', 'catalog.iso.approve'],
            'quyenhsx' => ['catalog.manufacturer.edit', 'catalog.manufacturer.delete', 'catalog.manufacturer.approve'],
            'quyendvdk' => ['catalog.lab.edit', 'catalog.lab.delete', 'catalog.lab.approve'],
            'quyenseri' => ['catalog.serial.generate', 'catalog.serial.assign', 'catalog.serial.delete'],
        ];

        $insOvr = $this->pdo->prepare(
            'INSERT IGNORE INTO sys_user_permission_overrides (canbo_id, permission_id, effect, note)
             SELECT :cid, id, :effect, :note FROM sys_permissions WHERE code = :code'
        );

        foreach ($flagMap as $col => $perms) {
            if ((int) ($c[$col] ?? 0) === 1) {
                foreach ($perms as $pCode) {
                    $insOvr->execute([
                        ':cid' => $canboId,
                        ':effect' => 'ALLOW',
                        ':note' => 'Auto-map từ tblcanbo.' . $col,
                        ':code' => $pCode,
                    ]);
                }
            }
        }

        if ((int) $c['level'] !== 0) {
            if ((int) $c['quyengv'] === 1 && (int) $c['quyenpd'] === 0) {
                foreach (['batch.approve_pdnb', 'batch.revoke_tdtt'] as $pCode) {
                    $insOvr->execute([
                        ':cid' => $canboId,
                        ':effect' => 'DENY',
                        ':note' => 'Auto-map: có quyengv nhưng không có quyenpd',
                        ':code' => $pCode,
                    ]);
                }
            }
            if ((int) $c['quyenpd'] === 1 && (int) $c['quyengv'] === 0) {
                foreach (['dossier.assign', 'transfer.request'] as $pCode) {
                    $insOvr->execute([
                        ':cid' => $canboId,
                        ':effect' => 'DENY',
                        ':note' => 'Auto-map: có quyenpd nhưng không có quyengv',
                        ':code' => $pCode,
                    ]);
                }
            }
        }
    }

    /**
     * Parse cột `abc` (VD "'A','B'" hoặc "A,B") + `ma_i` thành mảng mã miền sạch ['A','B'].
     *
     * @return array<int, string>
     */
    private function parseAllowedRegions(string $maI, string $abc): array
    {
        $regions = [];
        $cleanAbc = str_replace(["'", '"', ' '], '', strtoupper($abc));
        if ($cleanAbc !== '') {
            foreach (explode(',', $cleanAbc) as $part) {
                $part = trim($part);
                if (in_array($part, ['A', 'B', 'C', 'Q'], true)) {
                    $regions[$part] = true;
                }
            }
        }

        $cleanMaI = strtoupper(trim($maI));
        if (in_array($cleanMaI, ['A', 'B', 'C', 'Q'], true)) {
            $regions[$cleanMaI] = true;
        }

        if (empty($regions)) {
            return ['A'];
        }

        return array_keys($regions);
    }
}
