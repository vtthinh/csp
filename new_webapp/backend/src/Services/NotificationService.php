<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Dịch vụ tạo và truy vấn Thông báo hệ thống (cnhq_notifications).
 * Mọi lỗi ghi thông báo đều được bắt an toàn để không làm gián đoạn giao dịch nghiệp vụ chính.
 */
final class NotificationService
{
    /**
     * Gửi thông báo tới danh sách user_id (tự động loại trùng và bỏ qua actorId).
     *
     * @param array<int, int|string|null> $recipientIds
     */
    public static function notifyUsers(
        PDO $db,
        array $recipientIds,
        string $eventType,
        string $title,
        string $message,
        ?int $dossierId = null,
        ?string $soHoSo = null,
        ?string $linkUrl = null,
        string $category = 'dossier',
        int $actorId = 0,
        string $actorName = ''
    ): void {
        $ids = [];
        foreach ($recipientIds as $raw) {
            $uid = (int) $raw;
            if ($uid > 0 && $uid !== $actorId) {
                $ids[$uid] = $uid;
            }
        }
        if (empty($ids)) {
            return;
        }

        $finalLink = $linkUrl;
        if ($finalLink === null && $dossierId !== null && $dossierId > 0) {
            $finalLink = '/dossiers/' . $dossierId;
        }

        try {
            $stmt = $db->prepare(
                'INSERT INTO cnhq_notifications
                 (user_id, dossier_id, so_ho_so, category, event_type, title, message, link_url, is_read, actor_id, actor_name)
                 VALUES (:uid, :did, :shs, :cat, :evt, :title, :msg, :link, 0, :aid, :aname)'
            );
            foreach ($ids as $uid) {
                $stmt->execute([
                    ':uid' => $uid,
                    ':did' => $dossierId,
                    ':shs' => $soHoSo,
                    ':cat' => $category,
                    ':evt' => $eventType,
                    ':title' => mb_substr($title, 0, 250),
                    ':msg' => $message,
                    ':link' => $finalLink,
                    ':aid' => $actorId > 0 ? $actorId : null,
                    ':aname' => $actorName !== '' ? $actorName : null,
                ]);
            }
        } catch (\Throwable) {
            // Bỏ qua an toàn nếu bảng cnhq_notifications chưa được cài đặt
        }
    }

    /**
     * Tìm danh sách cán bộ có quyền phê duyệt nội bộ (quyenpd = 1) của miền + Giám đốc / LĐTT.
     *
     * @return array<int, int>
     */
    public static function findStopResumeApprovers(PDO $db, string $maI): array
    {
        try {
            $stmt = $db->prepare(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 LEFT JOIN sys_user_roles ur ON ur.canbo_id = c.id
                 LEFT JOIN sys_roles r ON r.id = ur.role_id
                 WHERE c.trangthai = 'Enable'
                   AND (
                     (c.quyenpd = 1 AND (UPPER(c.ma_i) = :ma_i OR UPPER(COALESCE(c.abc, '')) LIKE :ma_like))
                     OR r.code IN ('LANH_DAO_TT', 'SUPER_ADMIN')
                     OR LOWER(COALESCE(c.chucdanh, '')) LIKE '%giám đốc%'
                   )"
            );
            $reg = strtoupper(trim($maI)) ?: 'A';
            $stmt->execute([':ma_i' => $reg, ':ma_like' => '%' . $reg . '%']);
            return array_map('intval', $stmt->fetchAll(PDO::FETCH_COLUMN));
        } catch (\Throwable) {
            return [];
        }
    }

    /**
     * Tìm lãnh đạo phân công / phê duyệt nội bộ của miền (quyengv = 1 hoặc quyenpd = 1).
     *
     * @return array<int, int>
     */
    public static function findRegionLeaders(PDO $db, string $maI, bool $onlyPd = false): array
    {
        try {
            $cond = $onlyPd ? 'c.quyenpd = 1' : '(c.quyengv = 1 OR c.quyenpd = 1)';
            $stmt = $db->prepare(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 WHERE c.trangthai = 'Enable'
                   AND {$cond}
                   AND (UPPER(c.ma_i) = :ma_i OR UPPER(COALESCE(c.abc, '')) LIKE :ma_like)"
            );
            $reg = strtoupper(trim($maI)) ?: 'A';
            $stmt->execute([':ma_i' => $reg, ':ma_like' => '%' . $reg . '%']);
            return array_map('intval', $stmt->fetchAll(PDO::FETCH_COLUMN));
        } catch (\Throwable) {
            return [];
        }
    }

    /**
     * Tìm cán bộ Thẩm định tập trung (quyentdtt = 1 / THAM_DINH_TT).
     *
     * @return array<int, int>
     */
    public static function findTdttApprovers(PDO $db): array
    {
        try {
            $stmt = $db->query(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 LEFT JOIN sys_user_roles ur ON ur.canbo_id = c.id
                 LEFT JOIN sys_roles r ON r.id = ur.role_id
                 WHERE c.trangthai = 'Enable'
                   AND (c.quyentdtt = 1 OR r.code = 'THAM_DINH_TT')"
            );
            return array_map('intval', $stmt->fetchAll(PDO::FETCH_COLUMN));
        } catch (\Throwable) {
            return [];
        }
    }

    /**
     * Tìm Lãnh đạo Trung tâm (quyenlc = 1 / LANH_DAO_TT).
     *
     * @return array<int, int>
     */
    public static function findCenterLeaders(PDO $db): array
    {
        try {
            $stmt = $db->query(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 LEFT JOIN sys_user_roles ur ON ur.canbo_id = c.id
                 LEFT JOIN sys_roles r ON r.id = ur.role_id
                 WHERE c.trangthai = 'Enable'
                   AND (c.quyenlc = 1 OR r.code = 'LANH_DAO_TT')"
            );
            return array_map('intval', $stmt->fetchAll(PDO::FETCH_COLUMN));
        } catch (\Throwable) {
            return [];
        }
    }
}
