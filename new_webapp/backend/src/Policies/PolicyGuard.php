<?php
declare(strict_types=1);

namespace App\Policies;

use App\Core\Response;

/**
 * Lớp bảo vệ 3: Kiểm soát Phạm vi dữ liệu (Data Scope: ALL / MULTI_REGION / REGION / OWN)
 * và Chốt kiểm tra trạng thái quy trình (Workflow State Guard).
 */
final class PolicyGuard
{
    /**
     * Sinh mệnh đề SQL WHERE + params lọc hồ sơ theo Data Scope của người dùng hiện tại.
     *
     * @param array<string, mixed> $user
     * @return array{sql: string, params: array<string, mixed>}
     */
    public static function buildDossierScopeWhere(array $user, string $alias = 'd'): array
    {
        $scope = (string) ($user['data_scope'] ?? 'OWN');
        $prefix = $alias !== '' ? ($alias . '.') : '';

        if ($scope === 'ALL') {
            return ['sql' => '1 = 1', 'params' => []];
        }

        if ($scope === 'MULTI_REGION' || $scope === 'REGION') {
            /** @var array<int, string> $regions */
            $regions = $user['allowed_regions'] ?? [];
            if (empty($regions)) {
                $regions = [(string) ($user['ma_i'] ?? 'A')];
            }

            $placeholders = [];
            $params = [];
            foreach (array_values($regions) as $idx => $region) {
                $key = ':scope_ma_i_' . $idx;
                $placeholders[] = $key;
                $params[$key] = $region;
            }

            // Cho phép thấy hồ sơ thuộc miền quản lý HOẶC hồ sơ do chính user trực tiếp xử lý/thẩm định/tiếp nhận
            $params[':scope_uid_1'] = (int) $user['id'];
            $params[':scope_uid_2'] = (int) $user['id'];
            $params[':scope_uid_3'] = (int) $user['id'];

            $sql = sprintf(
                '(%sma_i IN (%s) OR %snguoi_xu_ly_id = :scope_uid_1 OR %snguoi_tham_dinh_id = :scope_uid_2 OR %snguoi_tiep_nhan_id = :scope_uid_3)',
                $prefix,
                implode(', ', $placeholders),
                $prefix,
                $prefix,
                $prefix
            );

            return ['sql' => $sql, 'params' => $params];
        }

        // OWN: chỉ xem hồ sơ mình xử lý / thẩm định / tiếp nhận
        $uid = (int) $user['id'];
        return [
            'sql' => sprintf(
                '(%snguoi_xu_ly_id = :scope_own_1 OR %snguoi_tham_dinh_id = :scope_own_2 OR %snguoi_tiep_nhan_id = :scope_own_3)',
                $prefix,
                $prefix,
                $prefix
            ),
            'params' => [
                ':scope_own_1' => $uid,
                ':scope_own_2' => $uid,
                ':scope_own_3' => $uid,
            ],
        ];
    }

    /**
     * Kiểm tra user có quyền truy cập một hồ sơ cụ thể hay không.
     *
     * @param array<string, mixed> $user
     * @param array<string, mixed> $dossier
     */
    public static function canAccessDossier(array $user, array $dossier): bool
    {
        $scope = (string) ($user['data_scope'] ?? 'OWN');
        if ($scope === 'ALL') {
            return true;
        }

        $uid = (int) $user['id'];
        if (
            (int) ($dossier['nguoi_xu_ly_id'] ?? 0) === $uid ||
            (int) ($dossier['nguoi_tham_dinh_id'] ?? 0) === $uid ||
            (int) ($dossier['nguoi_tiep_nhan_id'] ?? 0) === $uid
        ) {
            return true;
        }

        if ($scope === 'MULTI_REGION' || $scope === 'REGION') {
            $dossierRegion = strtoupper(trim((string) ($dossier['ma_i'] ?? '')));
            /** @var array<int, string> $regions */
            $regions = $user['allowed_regions'] ?? [];
            return in_array($dossierRegion, $regions, true);
        }

        return false;
    }

    /**
     * Chốt chặn chuyển trạng thái (Optimistic Workflow State Guard) — trả 409 Conflict nếu sai trạng thái.
     *
     * @param array<int, string> $allowedFromStatuses
     */
    public static function assertWorkflowTransition(string $currentStatus, array $allowedFromStatuses, string $actionLabel): void
    {
        if (!in_array($currentStatus, $allowedFromStatuses, true)) {
            Response::error(
                'INVALID_STATE_TRANSITION',
                sprintf('Không thể thực hiện "%s" khi hồ sơ đang ở trạng thái "%s".', $actionLabel, $currentStatus),
                409,
                [
                    'current_status' => $currentStatus,
                    'allowed_statuses' => $allowedFromStatuses,
                ]
            );
        }
    }
}
