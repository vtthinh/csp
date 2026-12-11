<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Ghi nhận ý kiến xử lý theo từng sản phẩm vào bảng cnhq_comments (thay tblykienxl cũ)
 * để phục vụ hiển thị tiến trình xử lý và xuất Phiếu đánh giá hồ sơ (PĐG) chuẩn theo VB.NET.
 */
final class CommentLogService
{
    /**
     * Ghi 1 dòng ý kiến xử lý cho từng sản phẩm trong danh sách $productIds.
     *
     * @param array<int, int|string> $productIds
     */
    public static function recordForProducts(
        PDO $db,
        int $dossierId,
        string $soHoSo,
        array $productIds,
        string $yKien,
        string $nguoiYKien,
        ?string $ghiChu = null,
        int $trangThaiXl = 0
    ): void {
        $text = trim($yKien);
        if ($dossierId <= 0 || $text === '') {
            return;
        }

        $ids = [];
        foreach ($productIds as $pid) {
            $i = (int) $pid;
            if ($i > 0) {
                $ids[$i] = $i;
            }
        }
        if (empty($ids)) {
            return;
        }

        try {
            $stmt = $db->prepare(
                'INSERT INTO cnhq_comments (dossier_id, so_ho_so, idtn, nguoi_y_kien, trang_thai_xl, y_kien, ghi_chu)
                 VALUES (:did, :shs, :idtn, :ny, :tt, :yk, :gc)'
            );
            foreach ($ids as $pid) {
                $stmt->execute([
                    ':did' => $dossierId,
                    ':shs' => $soHoSo,
                    ':idtn' => $pid,
                    ':ny' => $nguoiYKien,
                    ':tt' => $trangThaiXl,
                    ':yk' => $text,
                    ':gc' => ($ghiChu !== null && trim($ghiChu) !== '') ? trim($ghiChu) : null,
                ]);
            }
        } catch (\Throwable) {
            // Không làm gián đoạn giao dịch chính nếu bảng comment gặp lỗi ngoài ý muốn
        }
    }

    /**
     * Ghi 1 dòng ý kiến xử lý cho TẤT CẢ sản phẩm thuộc hồ sơ $dossierId.
     */
    public static function recordForDossier(
        PDO $db,
        int $dossierId,
        string $soHoSo,
        string $yKien,
        string $nguoiYKien,
        ?string $ghiChu = null,
        int $trangThaiXl = 0
    ): void {
        $pStmt = $db->prepare('SELECT id FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC, id ASC');
        $pStmt->execute([':did' => $dossierId]);
        $pids = $pStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($pids)) {
            return;
        }
        self::recordForProducts($db, $dossierId, $soHoSo, $pids, $yKien, $nguoiYKien, $ghiChu, $trangThaiXl);
    }

    /**
     * Ghi 1 dòng ý kiến xử lý cho TẤT CẢ sản phẩm thuộc đợt $batchId.
     */
    public static function recordForBatch(
        PDO $db,
        int $dossierId,
        int $batchId,
        string $soHoSo,
        string $yKien,
        string $nguoiYKien,
        ?string $ghiChu = null,
        int $trangThaiXl = 0
    ): void {
        $pStmt = $db->prepare('SELECT id FROM cnhq_products WHERE dossier_id = :did AND batch_id = :bid ORDER BY stt ASC, id ASC');
        $pStmt->execute([':did' => $dossierId, ':bid' => $batchId]);
        $pids = $pStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($pids)) {
            return;
        }
        self::recordForProducts($db, $dossierId, $soHoSo, $pids, $yKien, $nguoiYKien, $ghiChu, $trangThaiXl);
    }

    /**
     * Chuẩn hóa danh xưng "anh" / "chị" theo cột gioitinh của tblcanbo (khớp frmGiaoXuLy.vb).
     */
    public static function salutation(?string $gioitinh): string
    {
        return strcasecmp(trim((string) $gioitinh), 'Nam') === 0 ? 'anh' : 'chị';
    }
}
