# Thiết kế Chuẩn hóa Cơ sở dữ liệu (`tblcnhq` -> Hệ bảng `cnhq_*`)

> **Phạm vi:** Phân tích 100% toàn bộ **129 cột** của bảng `tblcnhq` cùng các bảng liên quan trong `old_vbnet/db_phongchungnhan.sql`, `old_vbnet/sp_LuuTiepNhanCNHQ.txt` và toàn bộ mã nguồn VB.NET `old_vbnet/ChungNhanTools/`.
> **Nguyên tắc ràng buộc:** **KHÔNG** chỉnh sửa hay xóa cấu trúc bảng `tblcnhq` và các bảng cũ (`tbl*`). Toàn bộ bảng mới sử dụng tiền tố `cnhq_` (và `sys_` cho phân quyền mới) để vận hành song song an toàn với ứng dụng VB.NET cho đến ngày cắt chuyển chính thức.

---

## 1. Phân tích hiện trạng & các vấn đề kiến trúc của `tblcnhq`

Qua quét toàn bộ DDL (`db_phongchungnhan.sql`) và mã nguồn VB.NET (46 file `.vb` đọc/ghi trực tiếp `tblcnhq`), bảng `tblcnhq` hiện có **129 cột** và gặp 6 vấn đề cấu trúc nghiêm trọng:

1. **Lẫn lộn đa cấp thực thể (Vi phạm 2NF/3NF):**
   - Mỗi dòng trong `tblcnhq` đại diện cho **1 sản phẩm/ký hiệu (`ky_hieu`)**, nhưng lại lặp lại toàn bộ ~45 cột cấp **Hồ sơ (`so_ho_so`)** (thông tin Doanh nghiệp đề nghị, Đơn vị báo phí, Người liên hệ, Phân công xử lý, Đoàn đánh giá, Luân chuyển, Gia hạn).
   - Hệ quả thực tế: khi sửa thông tin doanh nghiệp trực tiếp trên lưới `frmTiepNhanEdit1` (theo `id`), chỉ 1 sản phẩm thay đổi còn các sản phẩm khác trong cùng `so_ho_so` bị lệch dữ liệu.
2. **Nhồi quan hệ 1-N vào chuỗi phân cách `#*` và `,` (Vi phạm 1NF):**
   - **Nhiều nhà máy / Chứng chỉ ISO:** 7 cột (`nha_may_san_xuat`, `dia_chi_noi_san_xuat`, `so_gcn_iso_pt1`, `ngay_cap_iso_pt1`, `ngay_het_han_iso_pt1`, `to_chuc_cap_iso_pt1`, `loai_chung_chi`) nối nhiều giá trị song song bằng `#*`. Ép kiểu ngày tháng (`ngay_cap_iso_pt1`, `ngay_het_han_iso_pt1`) phải lưu dạng `TEXT` → không index, không sort, dễ lệch độ dài mảng.
   - **Nhiều kết quả đo kiểm (KQĐK):** 6 cột (`ten_don_vi_do_kiem_vn/en`, `nguon_goc_sp_mau`, `serial_mau_san_pham_do_kiem`, `so_ket_qua_do_kiem`, `ngay_cap_ket_qua_do`) nối song song bằng `#*`.
   - **Nhiều Tờ khai hải quan & Hóa đơn PT7:** `so_to_khai_hai_quan_pt7`, `ngay_to_khai_hai_quan_pt7`, `so_hoa_don_pt7`, `ngay_hoa_don_pt7` nối bằng `#*` (ngày tháng cũng bị lưu dạng `TEXT`).
   - **Nhiều QCVN:** `quy_chuan_ky_thuat` nối bằng `, ` (có khoảng trắng) khiến `FIND_IN_SET` ở `frmTraCuuHs` bỏ sót kết quả và phải hack chuỗi `"2G, 3G và 4G" -> "2G3G4G"` trong `ModBaoPhi`.
3. **Lẫn lộn cấp Đợt phê duyệt / Thông báo phí (`idpheduyet`):**
   - Một `so_ho_so` có thể chia thành nhiều đợt đề nghị phê duyệt (`idpheduyet`) tách theo nhóm `cap_gcn = 1` và `cap_gcn = 0`, mỗi đợt sinh một `so_thong_bao_nop_tien`, một tập chi tiết phí `tblbaophi`, và sau đó gắn hóa đơn `so_hoa_don`/`ngay_hoa_don`. Việc lặp lại trên từng dòng sản phẩm gây lỗi **Cartesian Join nhân gấp N lần doanh thu** trong `frmReport.vb`.
4. **Cột mang tên dễ gây hiểu nhầm nghiêm trọng & cột tiếng Việt có dấu:**
   - `loaihinh_cnhq` (default `'A'`) thực chất là **Mã S** trong cấu trúc số GCN (`INNNNDDMMYY S PPP TL`), lấy từ `tbltensp.ma_s`; còn loại hình đề nghị (`Chứng nhận mới / mở rộng / lại`) lại nằm ở `loaihinh_dn_cnhq`.
   - `ngay_tiep_nhan` thực chất là **Ngày đăng ký** (lúc ở trạng thái `Đăng ký mới`), còn `ngay_tiep_nhan_2` mới là **Ngày tiếp nhận chính thức** (khi chuyển sang `Chờ phân công`).
   - Cột `` `Chọn` `` chứa ký tự tiếng Việt có dấu (không chuẩn SQL/ORM/API).
5. **Thiếu ràng buộc toàn vẹn & chỉ mục thiết yếu:**
   - Chỉ có `PK(id)`, `UNIQUE(so_gcn)` và `KEY(sync_status)`. Không có index trên `so_ho_so`, `trang_thai`, `idpheduyet`, `ma_i`, `ngay_tiep_nhan`, `nguoi_xu_ly`, `so_thong_bao_nop_tien`, `ma_so_dn`.
   - Không có khóa ngoại (FK), toàn bộ liên kết giữa `tblcnhq` với `tblcanbo`, `tbldn1/2/3`, `tblbaophi`, `tblykienxl`, `tblluanchuyen`, `tbllaymau2` đều khớp bằng chuỗi text (`hoten`, `so_ho_so`, `idpheduyet`).
6. **Cột UI state, cột chết/legacy và cột đồng bộ hệ thống ngoài trộn chung:**
   - Cột UI/cờ tạm: `Chọn`, `Tick`, `dadoc`, `nhac_nho`.
   - Cột không còn code VB.NET sử dụng (0 tham chiếu hoặc chỉ copy thụ động): `ngay_hs_hop_le`, `ghichuupdate`, `trang_thai_json`, `so_tbp`, `combo_hd`, `combo_dg`, `ma_nnnn` (chỉ có trong script cũ).
   - Cột đồng bộ DB đích (có trigger `trg_tblcnhq_sync_reset` theo dõi **58 cột**): `sync_status`, `synced_at`, `sync_error`, `synced_gcn`.

---

## 2. Kiến trúc Schema Chuẩn hóa Đề xuất (11 bảng tiền tố `cnhq_`)

### Sơ đồ quan hệ thực thể (ERD)

```mermaid
erDiagram
    cnhq_dossiers ||--o{ cnhq_evaluations : "1-N (Đoàn đánh giá)"
    cnhq_dossiers ||--o{ cnhq_approval_batches : "1-N (Đợt phê duyệt)"
    cnhq_dossiers ||--o{ cnhq_products : "1-N (Sản phẩm / Ký hiệu)"
    cnhq_approval_batches ||--o{ cnhq_products : "1-N (Gom nhóm duyệt)"
    cnhq_approval_batches ||--o| cnhq_fee_notices : "1-1 (Thông báo phí & HĐ)"
    cnhq_fee_notices ||--o{ cnhq_fee_notice_items : "1-N (Chi tiết khoản phí)"
    cnhq_products ||--o{ cnhq_product_qcvns : "1-N (QCVN áp dụng)"
    cnhq_products ||--o{ cnhq_product_factories : "1-N (Nhà máy & ISO)"
    cnhq_products ||--o| cnhq_product_pt7_lots : "1-1 (Lô hàng PT7)"
    cnhq_product_pt7_lots ||--o{ cnhq_product_pt7_docs : "1-N (TKHQ & HĐ PT7)"
    cnhq_products ||--o{ cnhq_product_test_reports : "1-N (Kết quả đo kiểm)"
    cnhq_products ||--o| cnhq_certificates : "1-1 (GCN & Sync Portal)"
    cnhq_dossiers ||--o{ cnhq_status_history : "1-N (Lịch sử trạng thái)"
```

### Chi tiết thiết kế từng bảng mới

#### 2.1. `cnhq_dossiers` — Hồ sơ chứng nhận hợp quy (Cấp hồ sơ `so_ho_so`)
Lưu 1 dòng duy nhất cho mỗi `so_ho_so`. Giữ **snapshot pháp lý** thông tin doanh nghiệp/đơn vị báo phí/người liên hệ tại thời điểm lập hồ sơ (để không bị thay đổi lịch sử khi doanh nghiệp đổi tên/địa chỉ sau này), đồng thời bổ sung FK tùy chọn sang danh mục (`dn1_id`, `dn2_id`, `dn3_id`) và cán bộ (`*_id`).

| Cột mới | Kiểu dữ liệu đề xuất | Ràng buộc & Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `so_ho_so` | `VARCHAR(50) NOT NULL` | `UNIQUE KEY uq_dossier_so_ho_so` |
| `so_tbg` | `VARCHAR(60) NULL` | Số thông báo giá (`xxxx/yyyy/BG-MB`) |
| `ma_i` | `CHAR(1) NOT NULL` | `'A'` (MB), `'B'` (MN), `'C'` (MT), `'Q'` (TEST); `INDEX` |
| `ngay_dang_ky` | `DATE NULL` | Map từ `ngay_tiep_nhan` (Ngày tạo đăng ký mới); `INDEX` |
| `ngay_tiep_nhan` | `DATE NULL` | Map từ `ngay_tiep_nhan_2` (Ngày chốt tiếp nhận sang Chờ phân công) |
| `ngay_hs_hop_le` | `DATE NULL` | Giữ lại cho nghiệp vụ xác nhận ngày HS đầy đủ hợp lệ |
| `nguoi_tiep_nhan_id` | `INT NULL` | FK logic -> `tblcanbo.id` |
| `nguoi_tiep_nhan` | `VARCHAR(120) NULL` | Snapshot họ tên người tiếp nhận |
| `hinh_thuc_nop_hs` | `VARCHAR(50) NOT NULL DEFAULT 'Trực tiếp'` | Trực tiếp / Qua bưu điện |
| `loaihinh_dn_cnhq` | `VARCHAR(100) NULL` | Chứng nhận mới / mở rộng / lại |
| `hsgom` | `TEXT NULL` | Thành phần hồ sơ nộp (khuyến nghị lưu JSON array hoặc CSV chuẩn hóa) |
| `tra_kq_tai` | `VARCHAR(100) NULL` | Nơi trả KQ (MB/MN/MT) |
| `hinh_thuc_tra` | `VARCHAR(100) NULL` | Trả trực tiếp / Chuyển phát nhanh |
| `hinhthuc_combo` | `ENUM('Không Combo','Combo 1 phần','Combo toàn phần') NOT NULL DEFAULT 'Không Combo'` | Map từ `hinhthuc` |
| `combo_hd` | `VARCHAR(100) NULL` | Số hợp đồng Combo (bảo toàn cột legacy) |
| `combo_dg` | `DECIMAL(15,2) NULL` | Đơn giá Combo (chuyển từ `double` sang `DECIMAL`) |
| `qrcode` | `VARCHAR(64) NULL` | Hash QR phiếu tiếp nhận |
| `ghichu` | `TEXT NULL` | Ghi chú chung hồ sơ / phiếu tiếp nhận |
| `dn1_id` | `INT NULL` | Tham chiếu `tbldn1.id` (nullable cho dữ liệu cũ) |
| `don_vi_de_nghi_cnhq_vn` | `VARCHAR(500) NULL` | Snapshot tên DN đề nghị CNHQ (VN) |
| `don_vi_de_nghi_cnhq_en` | `VARCHAR(500) NULL` | Snapshot tên DN đề nghị CNHQ (EN) |
| `ma_so_dn` | `VARCHAR(50) NULL` | Snapshot MST DN đề nghị; `INDEX` |
| `dia_chi_dang_ky_kinh_doanh` | `TEXT NULL` | Snapshot địa chỉ ĐKKD (VN) |
| `dia_chi_en` | `TEXT NULL` | Snapshot địa chỉ ĐKKD (EN) |
| `email_nhan_hoa_don` | `VARCHAR(255) NULL` | Email nhận hóa đơn |
| `dn2_id` | `INT NULL` | Tham chiếu `tbldn2.id` |
| `ten_don_vi_bao_phi` | `VARCHAR(500) NULL` | Snapshot tên đơn vị báo phí |
| `ma_so_dn_bao_phi` | `VARCHAR(50) NULL` | Snapshot MST đơn vị báo phí |
| `dia_chi_dkkd_don_vi_bao_phi` | `TEXT NULL` | Snapshot địa chỉ đơn vị báo phí |
| `email_dvbp` | `VARCHAR(255) NULL` | Email đơn vị báo phí |
| `dn3_id` | `INT NULL` | Tham chiếu `tbldn3.id` |
| `nguoi_lien_he` | `VARCHAR(255) NULL` | Snapshot người liên hệ |
| `so_dien_thoai` | `VARCHAR(50) NULL` | SĐT người liên hệ |
| `email_nlh` | `VARCHAR(255) NULL` | Email người liên hệ |
| `cccd` | `VARCHAR(50) NULL` | CCCD người liên hệ |
| `nguoi_giao_id` | `INT NULL` | FK -> `tblcanbo.id` |
| `nguoigiao` | `VARCHAR(120) NULL` | Snapshot người phân công |
| `ngay_giao_xu_ly` | `DATE NULL` | Map từ `ngaygiaoxuly` |
| `nguoi_xu_ly_id` | `INT NULL` | FK -> `tblcanbo.id`; `INDEX` |
| `nguoi_xu_ly` | `VARCHAR(120) NULL` | Snapshot NXL |
| `email_nxl` | `VARCHAR(120) NULL` | Snapshot email NXL |
| `nguoi_tham_dinh_id` | `INT NULL` | FK -> `tblcanbo.id`; `INDEX` |
| `nguoi_tham_dinh` | `VARCHAR(120) NULL` | Snapshot NTĐ nội bộ |
| `email_ntd` | `VARCHAR(120) NULL` | Snapshot email NTĐ nội bộ |
| `deadline` | `DATE NULL` | Hạn xử lý hiện hành; `INDEX` |
| `deadline_new` | `DATE NULL` | Hạn đề nghị gia hạn (reset `NULL` sau khi duyệt/từ chối) |
| `ngay_luan_chuyen` | `DATE NULL` | Ngày luân chuyển đơn vị gần nhất |
| `created_at` | `TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP` | Map từ `created` |
| `updated_at` | `TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP` | Map từ `updated` |

#### 2.2. `cnhq_evaluations` — Đoàn đánh giá & Lấy mẫu hiện trường (1-N theo hồ sơ)
Tách sạch 15 cột chỉ phát sinh khi lập đoàn đánh giá / lấy mẫu (PT5/PT7/PT1 không ISO).

| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `dossier_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_dossiers.id`, `INDEX` |
| `dia_chi_danh_gia` | `TEXT NULL` | Địa chỉ đánh giá / kho lấy mẫu |
| `nguoi_giao_dg_id` / `nguoigiaodg` | `INT NULL` / `VARCHAR(120) NULL` | Người lập đoàn ĐG |
| `nguoi_de_xuat_id` / `nguoidexuat` | `INT NULL` / `VARCHAR(120) NULL` | Người đề xuất thành lập đoàn |
| `phu_trach_bp_id` / `phutrachbp` | `INT NULL` / `VARCHAR(120) NULL` | Phụ trách bộ phận ký PĐX |
| `truong_doan_id` / `truongdoan` | `INT NULL` / `VARCHAR(120) NULL` | Trưởng đoàn đánh giá |
| `email_td` | `VARCHAR(120) NULL` | Email trưởng đoàn |
| `thanh_vien_id` / `thanhvien` | `INT NULL` / `VARCHAR(120) NULL` | Thành viên đoàn đánh giá |
| `email_tv` | `VARCHAR(120) NULL` | Email thành viên |
| `lai_xe_id` / `laixe` | `INT NULL` / `VARCHAR(120) DEFAULT 'Không sử dụng xe Trung tâm'` | Lái xe |
| `email_lx` | `VARCHAR(120) NULL` | Email lái xe |
| `nguoi_dai_dien` | `VARCHAR(255) NULL` | Đại diện DN khi đánh giá |
| `dai_dien_lay_mau` | `VARCHAR(255) NULL` | Đại diện DN khi lấy mẫu PT7 |
| `ngay_danh_gia` | `DATE NULL` | Map từ `ngaydg` |
| `ngay_hoan_thanh_dg` | `DATE NULL` | Ngày hoàn thành đánh giá |
| `created_at` / `updated_at` | `TIMESTAMP` | Audit thời gian |

#### 2.3. `cnhq_approval_batches` — Đợt đề nghị phê duyệt (Thay thế cơ chế `idpheduyet` tự ghép timestamp)
Mỗi khi NXL gom một nhóm sản phẩm trong hồ sơ để chuyển TĐNB → PDNB → TĐTT → Cấp GCN/TBP, tạo 1 dòng trong `cnhq_approval_batches` (sinh `batch_code` duy nhất trên server, không va chạm cùng giây).

| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `dossier_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_dossiers.id`, `INDEX` |
| `batch_code` | `VARCHAR(64) NOT NULL` | `UNIQUE`, map 1-1 từ `idpheduyet` cũ |
| `trang_thai` | `VARCHAR(80) NOT NULL` | Trạng thái hiện tại của đợt duyệt; `INDEX` |
| `trang_thai_json` | `JSON NULL` | Chuẩn hóa lịch sử chuyển trạng thái JSON (bảo toàn cột `trang_thai_json`) |
| `ngay_de_nghi_cap_gcn` | `DATE NULL` | Ngày NXL chuyển TĐNB |
| `so_lan_chuyen_tdnb` | `INT NOT NULL DEFAULT 0` | Tự động tăng `+1` mỗi lần chuyển TĐNB (fix bug cũ không tăng) |
| `time_gui_tdtt` | `DATETIME NULL` | Thời điểm LĐ đơn vị chuyển TĐTT |
| `nguoi_tham_dinh_2_id` / `nguoi_tham_dinh_2` | `INT NULL` / `VARCHAR(120) NULL` | Cán bộ TĐTT duyệt đợt |
| `so_lan_thu_hoi_pd` | `INT NOT NULL DEFAULT 0` | Tự động tăng `+1` khi thu hồi phê duyệt (fix bug cũ không tăng) |
| `is_read` | `TINYINT(1) NOT NULL DEFAULT 0` | Map từ `dadoc` (trên Web có thể mở rộng thành bảng `cnhq_user_reads` theo từng user) |
| `nhac_nho` | `TINYINT UNSIGNED NOT NULL DEFAULT 0` | Số lần cảnh báo lỗi dữ liệu trước khi chuyển TĐNB |
| `last_edit_by_id` / `last_edit` | `INT NULL` / `VARCHAR(120) NULL` | Người tác động dữ liệu gần nhất |
| `ghichu_update` | `TEXT NULL` | Map từ `ghichuupdate` (ghi chú bảo trì/cập nhật) |
| `created_at` / `updated_at` | `TIMESTAMP` | Audit thời gian |

#### 2.4. `cnhq_products` — Danh sách Sản phẩm / Ký hiệu trong hồ sơ (1-1 với `tblcnhq.id`)
Đây là bảng trục giữ ánh xạ 1-1 (`legacy_cnhq_id`) với từng dòng của `tblcnhq` cũ.

| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `legacy_cnhq_id` | `INT NULL` | `UNIQUE KEY`, map trực tiếp `tblcnhq.id` khi migrate/chạy song song |
| `dossier_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_dossiers.id`, `INDEX` |
| `batch_id` | `INT UNSIGNED NULL` | FK -> `cnhq_approval_batches.id`, `INDEX` |
| `stt` | `INT NOT NULL DEFAULT 1` | Thứ tự SP trong hồ sơ (cấp bằng `MAX(stt)+1` trong transaction) |
| `tensp_id` | `INT NULL` | Tham chiếu tùy chọn `tbltensp.id` |
| `ten_san_pham_vn` | `VARCHAR(500) NOT NULL` | Tên sản phẩm tiếng Việt |
| `ten_san_pham_en` | `VARCHAR(500) NULL` | Tên sản phẩm tiếng Anh |
| `ky_hieu` | `VARCHAR(255) NOT NULL` | Ký hiệu / Model sản phẩm; `INDEX` |
| `nhanhieu` | `VARCHAR(255) NULL` | Nhãn hiệu / Thương hiệu |
| `thong_tin_bo_sung` | `TEXT NULL` | Thông tin bổ sung kỹ thuật |
| `ma_hs` | `VARCHAR(50) NULL` | Mã HS (`XXXX.XX.XX`); `INDEX` |
| `hsx_id` | `INT NULL` | Tham chiếu tùy chọn `tblhsx1.id` |
| `hang_san_xuat_vn` | `VARCHAR(500) NULL` | Hãng sản xuất (VN) |
| `hang_san_xuat_en` | `VARCHAR(500) NULL` | Hãng sản xuất (EN) |
| `phuong_thuc_chung_nhan` | `ENUM('1','3','5','7') NOT NULL` | Phương thức chứng nhận; `INDEX` |
| `nguon_goc_nhap_khau_sxtn` | `VARCHAR(100) NULL` | Nhập khẩu / SXTN |
| `ma_loai_hinh_s` | `CHAR(1) NOT NULL DEFAULT 'A'` | **Map từ `loaihinh_cnhq`** (Mã S trong cấu trúc số GCN) |
| `ma_nhom_san_pham_ppp` | `VARCHAR(10) NULL` | Mã nhóm sản phẩm 3 ký tự (PPP) |
| `ma_nguon_goc_tl` | `VARCHAR(10) NULL` | Mã phương thức & nguồn gốc 2 ký tự (TL) |
| `quy_chuan_ky_thuat` | `TEXT NULL` | Cache chuỗi QCVN (nguồn chuẩn nằm tại `cnhq_product_qcvns`) |
| `ghi_chu_qcvn` | `TEXT NULL` | Ghi chú QCVN in lên GCN (TT29 / TT36) |
| `trang_thai` | `VARCHAR(80) NOT NULL DEFAULT 'Đăng ký mới'` | Trạng thái hiện tại của SP; `INDEX` |
| `cap_gcn` | `TINYINT(1) NOT NULL DEFAULT 1` | Cờ cấp GCN (`1=Có`, `0=Không`) |
| `cap_tbp` | `TINYINT(1) NOT NULL DEFAULT 1` | Cờ cấp TBP (`1=Có`, `0=Không`) |
| `is_selected` | `TINYINT(1) NOT NULL DEFAULT 1` | Map từ `` `Chọn` `` (bỏ dấu tiếng Việt; trên Web chủ yếu là UI state) |
| `is_ticked` | `TINYINT(1) NOT NULL DEFAULT 0` | Map từ `Tick` (chỉ giữ để tương thích migration) |
| `last_edit_by_id` / `last_edit` | `INT NULL` / `VARCHAR(120) NULL` | Người sửa dữ liệu SP gần nhất |
| `created_at` / `updated_at` | `TIMESTAMP` | Map từ `created` / `updated` |

#### 2.5. `cnhq_product_qcvns` — Chi tiết QCVN áp dụng cho từng sản phẩm (1-N)
Giải quyết lỗi `FIND_IN_SET` do khoảng trắng và tách chuỗi `"2G, 3G và 4G"` khi tính phí & tra cứu.

| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `product_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_products.id` (`ON DELETE CASCADE`) |
| `qcvn_id` | `INT NULL` | Tham chiếu `tblqcvn.id` |
| `qcvn_code` | `VARCHAR(150) NOT NULL` | Mã quy chuẩn chuẩn hóa đã `TRIM()` (VD: `QCVN 54:2020/BTTTT`); `INDEX` |
| `sort_order` | `SMALLINT NOT NULL DEFAULT 1` | Thứ tự hiển thị |

#### 2.6. `cnhq_product_factories` — Nhà máy sản xuất & Chứng chỉ ISO (1-N, tách khỏi chuỗi `#*`)
| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `product_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_products.id` (`ON DELETE CASCADE`), `INDEX` |
| `chung_chi_id` | `INT NULL` | Tham chiếu `tblchungchi.id` |
| `sort_order` | `SMALLINT NOT NULL DEFAULT 1` | Bảo toàn thứ tự gốc khi ghép ngược `#*` |
| `nha_may_san_xuat` | `VARCHAR(500) NULL` | Tên nhà máy sản xuất |
| `dia_chi_noi_san_xuat` | `TEXT NULL` | Địa chỉ nơi sản xuất |
| `so_gcn_iso_pt1` | `VARCHAR(255) NULL` | Số chứng chỉ ISO |
| `ngay_cap_iso_pt1` | `DATE NULL` | **Chuẩn hóa từ `TEXT` sang `DATE`** (lưu thêm `raw_ngay_cap_iso` nếu dữ liệu cũ có text phi chuẩn) |
| `ngay_het_han_iso_pt1` | `DATE NULL` | **Chuẩn hóa từ `TEXT` sang `DATE`** |
| `to_chuc_cap_iso_pt1` | `VARCHAR(500) NULL` | Tổ chức cấp ISO |
| `loai_chung_chi` | `VARCHAR(150) NULL` | Loại chứng chỉ (ISO 9001, IATF 16949...) |

#### 2.7. `cnhq_product_pt7_lots` & `cnhq_product_pt7_docs` — Thông tin Lô hàng & Chứng từ PT7
Tách 8 cột chỉ dùng cho Phương thức 7 khỏi sản phẩm PT1/PT3/PT5 và chuẩn hóa danh sách nhiều Tờ khai hải quan / Hóa đơn (`#*`).

- **`cnhq_product_pt7_lots`** (1-1 với `cnhq_products` khi PT=7):
  - `id` (`INT UNSIGNED PK`), `product_id` (`INT UNSIGNED UNIQUE FK`), `so_dang_ky_ktcl_pt7` (`VARCHAR(255)`), `ngay_xac_nhan_dang_ky_ktcl_pt7` (`DATE`), `so_luong_sp_cua_lo_hang_pt7` (`INT UNSIGNED`), `ghi_chu_thong_tin_lo_hang_pt7` (`TEXT`).
- **`cnhq_product_pt7_docs`** (1-N với `cnhq_product_pt7_lots`):
  - `id` (`INT UNSIGNED PK`), `pt7_lot_id` (`INT UNSIGNED FK`), `doc_type` (`ENUM('TKHQ','HOA_DON') NOT NULL`), `so_chung_tu` (`VARCHAR(255) NOT NULL` — map từ `so_to_khai_hai_quan_pt7` / `so_hoa_don_pt7`), `ngay_chung_tu` (`DATE NULL` — chuẩn hóa từ `TEXT` `ngay_to_khai_hai_quan_pt7` / `ngay_hoa_don_pt7`), `sort_order` (`SMALLINT DEFAULT 1`).

#### 2.8. `cnhq_product_test_reports` — Kết quả đo kiểm (1-N, tách khỏi chuỗi `#*`)
| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `product_id` | `INT UNSIGNED NOT NULL` | FK -> `cnhq_products.id` (`ON DELETE CASCADE`), `INDEX` |
| `dvdk_id` | `INT NULL` | Tham chiếu `tbldvdk.id` |
| `sort_order` | `SMALLINT NOT NULL DEFAULT 1` | Bảo toàn thứ tự gốc khi ghép ngược `#*` |
| `ten_don_vi_do_kiem_vn` | `VARCHAR(500) NULL` | Tên ĐVĐK tiếng Việt |
| `ten_don_vi_do_kiem_en` | `VARCHAR(500) NULL` | Tên ĐVĐK tiếng Anh |
| `nguon_goc_sp_mau` | `VARCHAR(255) NULL` | Nguồn gốc sản phẩm mẫu |
| `serial_mau_san_pham_do_kiem` | `VARCHAR(255) NULL` | Số serial mẫu đo kiểm |
| `so_ket_qua_do_kiem` | `VARCHAR(255) NULL` | Số phiếu KQĐK |
| `ngay_cap_ket_qua_do` | `DATE NULL` | **Chuẩn hóa từ `TEXT` sang `DATE`** |

#### 2.9. `cnhq_certificates` — Giấy chứng nhận hợp quy, Phôi & Đồng bộ Portal (1-1 với `cnhq_products`)
| Cột mới | Kiểu dữ liệu đề xuất | Ghi chú |
|---|---|---|
| `id` | `INT UNSIGNED AUTO_INCREMENT` | PK |
| `product_id` | `INT UNSIGNED NOT NULL` | `UNIQUE FK` -> `cnhq_products.id` |
| `ma_i` | `CHAR(1) NULL` | Mã miền cấp GCN (`A`/`B`/`C`/`Q`) |
| `ma_nnnn` | `INT UNSIGNED NULL` | Số thứ tự GCN trong năm theo miền (chỉ số nguyên, fix lỗi `MAX()` chuỗi!) |
| `so_gcn` | `VARCHAR(50) NULL` | `UNIQUE KEY`, số GCN tạm (`T...`) hoặc chính thức (`A0001...`) |
| `is_temp_gcn` | `TINYINT(1) NOT NULL DEFAULT 1` | `1` = số tạm `T...`, `0` = số GCN chính thức |
| `ngay_cap_gcn` | `DATE NULL` | Ngày cấp GCN; `INDEX` |
| `ngay_het_han_gcn` | `DATE NULL` | Ngày hết hạn GCN (PT1, PT3, PT5) |
| `serial_phoi_id` | `INT NULL` | Tham chiếu `tblserialgcn.id` |
| `so_serial_phoi_gcn` | `VARCHAR(100) NULL` | `UNIQUE KEY`, chống 2 GCN dùng chung 1 phôi! |
| `ngay_an_thong_tin` | `DATE NULL` | Ngày ẩn thông tin trên cổng tra cứu |
| `ghi_chu_ve_hieu_luc_gcn` | `TEXT NULL` | Ghi chú hiệu lực / đình chỉ / thu hồi GCN |
| `gcn_thay_the` | `VARCHAR(111) NULL` | Map từ `gcnthaythe` (số GCN bị thay thế) |
| `sync_status` | `TINYINT(1) NOT NULL DEFAULT 0` | `0`: Chưa đồng bộ, `1`: Đã đồng bộ, `2`: Lỗi đồng bộ; `INDEX` |
| `synced_at` | `DATETIME NULL` | Thời điểm đồng bộ thành công gần nhất |
| `sync_error` | `TEXT NULL` | Lý do lỗi đồng bộ gần nhất |
| `synced_gcn` | `VARCHAR(255) NULL` | Số GCN đã đồng bộ sang DB đích |

#### 2.10. `cnhq_fee_notices` & `cnhq_fee_notice_items` — Thông báo phí, Thanh toán & Hóa đơn
Tách hoàn toàn nghiệp vụ tài chính ra khỏi sản phẩm, chuyển toàn bộ số tiền sang `DECIMAL(15,2)` và giải quyết triệt để lỗi Cartesian Join khi lập báo cáo kế toán.

- **`cnhq_fee_notices`** (1-1 theo `batch_id`):
  - `id` (`INT UNSIGNED PK`), `dossier_id` (`INT UNSIGNED FK`), `batch_id` (`INT UNSIGNED UNIQUE FK`), `so_tbp_legacy` (`INT DEFAULT 0` — map từ `so_tbp`), `so_thong_bao_nop_tien` (`VARCHAR(100) UNIQUE`), `is_draft` (`TINYINT(1) DEFAULT 1` — `1`=`/DT`, `0`=`/BP-xx`), `ngay_tbp` (`DATE`), `ghi_chu_tbp` (`TEXT`), `tong_truoc_vat` (`DECIMAL(15,2) DEFAULT 0`), `vat_rate` (`DECIMAL(5,2) DEFAULT 10.00`), `tien_vat` (`DECIMAL(15,2) DEFAULT 0`), `tong_sau_vat` (`DECIMAL(15,2) DEFAULT 0`), `so_hoa_don` (`VARCHAR(100) NULL`), `ngay_hoa_don` (`DATE NULL`), `thanhtoan` (`VARCHAR(100) NULL`), `paid_at` (`DATETIME NULL`), `created_at`, `updated_at`.
- **`cnhq_fee_notice_items`** (1-N theo `fee_notice_id` — thay thế chuẩn hóa cho `tblbaophi`):
  - `id`, `fee_notice_id` (`FK`), `is_active` (`TINYINT(1) DEFAULT 1`, thay `Tick`), `stt` (`VARCHAR(20)`), `loaiphi` (`VARCHAR(255)`), `dongia` (`DECIMAL(15,2)`), `soluong` (`DECIMAL(10,2)`), `thanhtien` (`DECIMAL(15,2)`), `sl1`, `dot1` (`DECIMAL(15,2)`), `sl2`, `dot2` (`DECIMAL(15,2)`), `ghichu` (`TEXT`), `created_at`, `updated_at`.

#### 2.11. Bảng hỗ trợ vận hành (`cnhq_counters` & `cnhq_status_history`)
- **`cnhq_counters`**: Bộ đếm nguyên tử (`counter_key VARCHAR(64) PK`, `nam SMALLINT NOT NULL`, `current_value INT UNSIGNED NOT NULL DEFAULT 0`) khóa bằng `SELECT ... FOR UPDATE` trong transaction PDO cho tất cả chuỗi số: `SO_HO_SO:{nam}`, `SO_GCN:{ma_i}:{nam}`, `SO_TBP:{mien}:{nam}`, `MA_QUAN_LY:{VN|INT}`.
- **`cnhq_status_history`**: Lịch sử chuyển trạng thái bất biến (`id`, `dossier_id`, `batch_id`, `product_id`, `from_status`, `to_status`, `action`, `actor_id`, `actor_name`, `reason`, `meta_json`, `created_at`).

---

## 3. Bảng Ánh xạ Đầy đủ 100% (129/129 cột của `tblcnhq`)

> Đảm bảo **không mất bất kỳ cột hay dữ liệu nào** (kể cả các cột legacy chưa dùng trong VB.NET và 4 cột đồng bộ Portal).

| STT | Cột cũ (`tblcnhq`) | Kiểu cũ | Ý nghĩa nghiệp vụ (theo code VB.NET) | Bảng mới.Cột mới | Kiểu mới | Quy tắc chuyển đổi & Lưu ý |
|---:|---|---|---|---|---|---|
| 1 | `id` | `int(11)` | Khóa chính từng dòng sản phẩm | `cnhq_products.legacy_cnhq_id` (và sinh `id` mới) | `INT UNSIGNED` | Giữ nguyên giá trị làm cầu nối 1-1 chạy song song với `tblcnhq` & `tblykienxl.idtn` |
| 2 | `so_ho_so` | `varchar(255)` | Mã số hồ sơ (`0001/2026/MB`) | `cnhq_dossiers.so_ho_so` | `VARCHAR(50) UNIQUE` | `TRIM(so_ho_so)`; gộp tất cả dòng cùng `so_ho_so` thành 1 dossier |
| 3 | `ngay_tiep_nhan` | `date` | Ngày đăng ký hồ sơ (ban đầu) | `cnhq_dossiers.ngay_dang_ky` | `DATE` | Đổi tên tường minh phân biệt với `ngay_tiep_nhan_2`; lấy `MIN(ngay_tiep_nhan)` theo hồ sơ |
| 4 | `ngay_tiep_nhan_2` | `date` | Ngày tiếp nhận chính thức (chuyển Chờ phân công) | `cnhq_dossiers.ngay_tiep_nhan` | `DATE` | Giữ nguyên ngày `DATE` |
| 5 | `nguoi_tiep_nhan` | `varchar(255)` | Họ tên cán bộ tiếp nhận | `cnhq_dossiers.nguoi_tiep_nhan` (+ `nguoi_tiep_nhan_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` theo `hoten`, vẫn giữ snapshot text |
| 6 | `don_vi_de_nghi_cnhq_vn` | `text` | Tên DN đề nghị CNHQ (Tiếng Việt) | `cnhq_dossiers.don_vi_de_nghi_cnhq_vn` (+ `dn1_id`) | `VARCHAR(500)` | Copy nguyên bản; lookup `tbldn1.id` nếu khớp |
| 7 | `don_vi_de_nghi_cnhq_en` | `text` | Tên DN đề nghị CNHQ (Tiếng Anh) | `cnhq_dossiers.don_vi_de_nghi_cnhq_en` | `VARCHAR(500)` | Copy nguyên bản |
| 8 | `ma_so_dn` | `varchar(255)` | Mã số thuế DN đề nghị CNHQ | `cnhq_dossiers.ma_so_dn` | `VARCHAR(50)` | `TRIM()`; kiểm tra lại dữ liệu bị bug `frmAddDoanhNghiep` ghi đè MST DVBP |
| 9 | `dia_chi_dang_ky_kinh_doanh` | `text` | Địa chỉ ĐKKD DN đề nghị (VN) | `cnhq_dossiers.dia_chi_dang_ky_kinh_doanh` | `TEXT` | Copy nguyên bản |
| 10 | `dia_chi_en` | `text` | Địa chỉ ĐKKD DN đề nghị (EN) | `cnhq_dossiers.dia_chi_en` | `TEXT` | Copy nguyên bản |
| 11 | `email_nhan_hoa_don` | `varchar(255)` | Email nhận hóa đơn / trao đổi DN | `cnhq_dossiers.email_nhan_hoa_don` | `VARCHAR(255)` | `TRIM()` |
| 12 | `ten_don_vi_bao_phi` | `varchar(255)` | Tên đơn vị báo phí / thanh toán | `cnhq_dossiers.ten_don_vi_bao_phi` (+ `dn2_id`) | `VARCHAR(500)` | Copy nguyên bản; lookup `tbldn2.id` nếu khớp |
| 13 | `ma_so_dn_bao_phi` | `varchar(255)` | MST đơn vị báo phí | `cnhq_dossiers.ma_so_dn_bao_phi` | `VARCHAR(50)` | `TRIM()` |
| 14 | `dia_chi_dkkd_don_vi_bao_phi` | `text` | Địa chỉ ĐKKD đơn vị báo phí | `cnhq_dossiers.dia_chi_dkkd_don_vi_bao_phi` | `TEXT` | Copy nguyên bản |
| 15 | `email_dvbp` | `text` | Email đơn vị báo phí | `cnhq_dossiers.email_dvbp` | `VARCHAR(255)` | `TRIM()` |
| 16 | `nguoi_lien_he` | `varchar(255)` | Họ tên người liên hệ | `cnhq_dossiers.nguoi_lien_he` (+ `dn3_id`) | `VARCHAR(255)` | Copy nguyên bản |
| 17 | `so_dien_thoai` | `varchar(255)` | SĐT người liên hệ | `cnhq_dossiers.so_dien_thoai` | `VARCHAR(50)` | `TRIM()` |
| 18 | `email_nlh` | `text` | Email người liên hệ | `cnhq_dossiers.email_nlh` | `VARCHAR(255)` | `TRIM()` |
| 19 | `cccd` | `text` | Số CCCD người liên hệ | `cnhq_dossiers.cccd` | `VARCHAR(50)` | `TRIM()` |
| 20 | `nguoi_xu_ly` | `varchar(255)` | Họ tên cán bộ xử lý (NXL) | `cnhq_dossiers.nguoi_xu_ly` (+ `nguoi_xu_ly_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` |
| 21 | `nguoi_tham_dinh` | `varchar(255)` | Họ tên cán bộ thẩm định nội bộ (NTĐ) | `cnhq_dossiers.nguoi_tham_dinh` (+ `nguoi_tham_dinh_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` |
| 22 | `nguoi_tham_dinh_2` | `text` | Họ tên cán bộ thẩm định tập trung (TĐTT) | `cnhq_approval_batches.nguoi_tham_dinh_2` (+ `_id`) | `VARCHAR(120)` + `INT` | Gắn theo đợt phê duyệt (`idpheduyet`) |
| 23 | `ten_san_pham_vn` | `varchar(255)` | Tên sản phẩm tiếng Việt | `cnhq_products.ten_san_pham_vn` (+ `tensp_id`) | `VARCHAR(500)` | Copy nguyên bản; lookup `tbltensp.id` |
| 24 | `ten_san_pham_en` | `varchar(255)` | Tên sản phẩm tiếng Anh | `cnhq_products.ten_san_pham_en` | `VARCHAR(500)` | Copy nguyên bản |
| 25 | `ky_hieu` | `varchar(255)` | Ký hiệu / Model sản phẩm | `cnhq_products.ky_hieu` | `VARCHAR(255)` | `TRIM()` |
| 26 | `thong_tin_bo_sung` | `text` | Thông tin bổ sung kỹ thuật SP | `cnhq_products.thong_tin_bo_sung` | `TEXT` | Copy nguyên bản |
| 27 | `ma_hs` | `varchar(255)` | Mã HS hải quan (`XXXX.XX.XX`) | `cnhq_products.ma_hs` | `VARCHAR(50)` | `TRIM()` |
| 28 | `hang_san_xuat_vn` | `text` | Tên hãng sản xuất (VN) | `cnhq_products.hang_san_xuat_vn` (+ `hsx_id`) | `VARCHAR(500)` | Copy nguyên bản |
| 29 | `hang_san_xuat_en` | `text` | Tên hãng sản xuất (EN) | `cnhq_products.hang_san_xuat_en` | `VARCHAR(500)` | Copy nguyên bản |
| 30 | `nha_may_san_xuat` | `text` | Danh sách nhà máy SX (ghép `#*`) | `cnhq_product_factories.nha_may_san_xuat` | `VARCHAR(500)` | Tách chuỗi theo `#*` thành N dòng theo `sort_order` |
| 31 | `dia_chi_noi_san_xuat` | `text` | Danh sách địa chỉ nơi SX (ghép `#*`) | `cnhq_product_factories.dia_chi_noi_san_xuat` | `TEXT` | Tách theo `#*` ghép cặp đúng vị trí `sort_order` với cột 30 |
| 32 | `phuong_thuc_chung_nhan` | `varchar(255)` | Phương thức chứng nhận (`1`,`3`,`5`,`7`) | `cnhq_products.phuong_thuc_chung_nhan` | `ENUM('1','3','5','7')` | `TRIM()` |
| 33 | `dia_chi_danh_gia` | `text` | Địa chỉ đánh giá / kho lấy mẫu | `cnhq_evaluations.dia_chi_danh_gia` | `TEXT` | Chuyển sang bảng đoàn đánh giá theo `dossier_id` |
| 34 | `so_gcn_iso_pt1` | `varchar(255)` | Số chứng chỉ ISO (ghép `#*`) | `cnhq_product_factories.so_gcn_iso_pt1` | `VARCHAR(255)` | Tách theo `#*` ghép cặp `sort_order`; lookup `tblchungchi.id` |
| 35 | `ngay_cap_iso_pt1` | `text` | Ngày cấp ISO (ghép `#*` dạng `yyyy-MM-dd`) | `cnhq_product_factories.ngay_cap_iso_pt1` | `DATE` | Tách theo `#*`, parse `YYYY-MM-DD`; ghi log ngoại lệ nếu dữ liệu cũ sai format |
| 36 | `ngay_het_han_iso_pt1` | `text` | Ngày hết hạn ISO (ghép `#*` dạng `yyyy-MM-dd`) | `cnhq_product_factories.ngay_het_han_iso_pt1` | `DATE` | Tách theo `#*`, parse `YYYY-MM-DD` |
| 37 | `to_chuc_cap_iso_pt1` | `varchar(255)` | Tổ chức cấp chứng chỉ ISO (ghép `#*`) | `cnhq_product_factories.to_chuc_cap_iso_pt1` | `VARCHAR(500)` | Tách theo `#*` ghép cặp `sort_order` |
| 38 | `so_dang_ky_ktcl_pt7` | `varchar(255)` | Số đăng ký kiểm tra chất lượng (PT7) | `cnhq_product_pt7_lots.so_dang_ky_ktcl_pt7` | `VARCHAR(255)` | Chỉ tạo bản ghi khi PT=7 hoặc có dữ liệu PT7 khác rỗng |
| 39 | `ngay_xac_nhan_dang_ky_ktcl_pt7` | `date` | Ngày xác nhận ĐK KTCL (PT7) | `cnhq_product_pt7_lots.ngay_xac_nhan_dang_ky_ktcl_pt7` | `DATE` | Copy nguyên bản |
| 40 | `so_to_khai_hai_quan_pt7` | `varchar(255)` | Số tờ khai hải quan PT7 (ghép `#*`) | `cnhq_product_pt7_docs.so_chung_tu` (`doc_type='TKHQ'`) | `VARCHAR(255)` | Tách theo `#*` thành N dòng `doc_type='TKHQ'` |
| 41 | `ngay_to_khai_hai_quan_pt7` | `text` | Ngày TKHQ PT7 (ghép `#*`) | `cnhq_product_pt7_docs.ngay_chung_tu` (`doc_type='TKHQ'`) | `DATE` | Tách theo `#*`, parse `YYYY-MM-DD` ghép cặp `sort_order` |
| 42 | `so_luong_sp_cua_lo_hang_pt7` | `int(11)` | Số lượng sản phẩm trong lô hàng PT7 | `cnhq_product_pt7_lots.so_luong_sp_cua_lo_hang_pt7` | `INT UNSIGNED` | Copy nguyên bản (chuyển `<=0` hoặc lỗi sang `NULL` sau khi rà soát) |
| 43 | `ghi_chu_thong_tin_lo_hang_pt7` | `text` | Ghi chú lô hàng in lên GCN PT7 | `cnhq_product_pt7_lots.ghi_chu_thong_tin_lo_hang_pt7` | `TEXT` | Copy nguyên bản |
| 44 | `so_hoa_don_pt7` | `text` | Số hóa đơn thương mại lô hàng PT7 (ghép `#*`) | `cnhq_product_pt7_docs.so_chung_tu` (`doc_type='HOA_DON'`) | `VARCHAR(255)` | Tách theo `#*` thành N dòng `doc_type='HOA_DON'` |
| 45 | `ngay_hoa_don_pt7` | `text` | Ngày hóa đơn thương mại PT7 (ghép `#*`) | `cnhq_product_pt7_docs.ngay_chung_tu` (`doc_type='HOA_DON'`) | `DATE` | Tách theo `#*`, parse `YYYY-MM-DD` ghép cặp `sort_order` |
| 46 | `ma_i` | `text` | Mã khu vực/đơn vị (`A`=MB, `B`=MN, `C`=MT) | `cnhq_dossiers.ma_i` & `cnhq_certificates.ma_i` | `CHAR(1)` | Miền xử lý hiện hành ở `dossiers`, miền đã cấp GCN ở `certificates` |
| 47 | `ma_nnnn` | `int(11)` | 4 chữ số thứ tự GCN trong năm | `cnhq_certificates.ma_nnnn` | `INT UNSIGNED` | Parse tự động từ `so_gcn` chính thức (`SUBSTRING(so_gcn,2,4)`) nếu `NULL` |
| 48 | `ma_nhom_san_pham_ppp` | `varchar(255)` | Mã nhóm SP + số QCVN (3 ký tự PPP) | `cnhq_products.ma_nhom_san_pham_ppp` | `VARCHAR(10)` | `TRIM()` |
| 49 | `ma_nguon_goc_tl` | `varchar(255)` | Mã phương thức + nguồn gốc (2 ký tự TL) | `cnhq_products.ma_nguon_goc_tl` | `VARCHAR(10)` | `TRIM()` |
| 50 | `nguon_goc_nhap_khau_sxtn` | `varchar(255)` | Nguồn gốc sản phẩm (Nhập khẩu / SXTN) | `cnhq_products.nguon_goc_nhap_khau_sxtn` | `VARCHAR(100)` | `TRIM()` |
| 51 | `nguon_goc_sp_mau` | `varchar(255)` | Nguồn gốc sản phẩm mẫu đo kiểm (ghép `#*`) | `cnhq_product_test_reports.nguon_goc_sp_mau` | `VARCHAR(255)` | Tách theo `#*` ghép cặp `sort_order` |
| 52 | `so_ket_qua_do_kiem` | `varchar(255)` | Số phiếu kết quả đo kiểm (ghép `#*`) | `cnhq_product_test_reports.so_ket_qua_do_kiem` | `VARCHAR(255)` | Tách theo `#*` ghép cặp `sort_order` |
| 53 | `ngay_cap_ket_qua_do` | `text` | Ngày cấp kết quả đo kiểm (ghép `#*`) | `cnhq_product_test_reports.ngay_cap_ket_qua_do` | `DATE` | Tách theo `#*`, parse `YYYY-MM-DD` |
| 54 | `ten_don_vi_do_kiem_vn` | `text` | Tên đơn vị đo kiểm VN (ghép `#*`) | `cnhq_product_test_reports.ten_don_vi_do_kiem_vn` | `VARCHAR(500)` | Tách theo `#*`; lookup `tbldvdk.id` |
| 55 | `ten_don_vi_do_kiem_en` | `text` | Tên đơn vị đo kiểm EN (ghép `#*`) | `cnhq_product_test_reports.ten_don_vi_do_kiem_en` | `VARCHAR(500)` | Tách theo `#*` ghép cặp `sort_order` |
| 56 | `serial_mau_san_pham_do_kiem` | `varchar(255)` | Serial mẫu SP đo kiểm (ghép `#*`) | `cnhq_product_test_reports.serial_mau_san_pham_do_kiem` | `VARCHAR(255)` | Tách theo `#*` ghép cặp `sort_order` |
| 57 | `so_gcn` | `varchar(255)` | Số GCN tạm (`T...`) hoặc chính thức (`A/B/C...`) | `cnhq_certificates.so_gcn` (+ `is_temp_gcn`) | `VARCHAR(50) UNIQUE` | `is_temp_gcn = 1` nếu bắt đầu bằng `'T'`, ngược lại `0` |
| 58 | `so_tbg` | `text` | Số thông báo giá (`xxxx/yyyy/BG-MB`) | `cnhq_dossiers.so_tbg` | `VARCHAR(60)` | `TRIM()`, chuẩn hóa bỏ trùng `BG-BG` |
| 59 | `so_tbp` | `int(11)` | Cột đếm TBP legacy (không còn dùng ở VB.NET) | `cnhq_fee_notices.so_tbp_legacy` | `INT DEFAULT 0` | Bảo toàn nguyên trạng không mất dữ liệu |
| 60 | `ngay_tbp` | `date` | Ngày ban hành Thông báo nộp tiền | `cnhq_fee_notices.ngay_tbp` | `DATE` | Gắn theo đợt phí (`batch_id`) |
| 61 | `so_thong_bao_nop_tien` | `varchar(255)` | Số TBP dự thảo (`/DT`) hoặc chính thức (`/BP-xx`) | `cnhq_fee_notices.so_thong_bao_nop_tien` (+ `is_draft`) | `VARCHAR(100) UNIQUE` | `is_draft = 1` nếu kết thúc `/DT`, `0` nếu `/BP-*` |
| 62 | `ghi_chu_tbp` | `text` | Ghi chú in cuối Thông báo phí | `cnhq_fee_notices.ghi_chu_tbp` | `TEXT` | Chuyển mặc định chuỗi rác `'*en**en#'` thành `NULL` khi render |
| 63 | `so_hoa_don` | `text` | Số hóa đơn VAT đã xuất | `cnhq_fee_notices.so_hoa_don` | `VARCHAR(100)` | Gắn theo đợt TBP (`cnhq_fee_notices`) |
| 64 | `ngay_hoa_don` | `date` | Ngày xuất hóa đơn VAT | `cnhq_fee_notices.ngay_hoa_don` | `DATE` | Gắn theo đợt TBP |
| 65 | `thanhtoan` | `text` | Hình thức thanh toán (Chuyển khoản / Tiền mặt...) | `cnhq_fee_notices.thanhtoan` | `VARCHAR(100)` | Gắn theo đợt TBP |
| 66 | `ngay_de_nghi_cap_gcn` | `date` | Ngày NXL chuyển thẩm định nội bộ / đề nghị cấp GCN | `cnhq_approval_batches.ngay_de_nghi_cap_gcn` | `DATE` | Gắn theo `batch_id` |
| 67 | `ngay_cap_gcn` | `date` | Ngày ký cấp GCN chính thức | `cnhq_certificates.ngay_cap_gcn` | `DATE` | Copy nguyên bản |
| 68 | `ngay_het_han_gcn` | `date` | Ngày hết hạn hiệu lực GCN | `cnhq_certificates.ngay_het_han_gcn` | `DATE` | Copy nguyên bản |
| 69 | `quy_chuan_ky_thuat` | `text` | Danh sách QCVN áp dụng (phân cách `, `) | `cnhq_product_qcvns.qcvn_code` + cache `cnhq_products.quy_chuan_ky_thuat` | `VARCHAR(150)` / `TEXT` | Tách thông minh (bảo vệ `"2G, 3G và 4G"`), `TRIM()` từng QCVN |
| 70 | `ghi_chu_qcvn` | `text` | Ghi chú QCVN in trên GCN (theo TT29 / TT36) | `cnhq_products.ghi_chu_qcvn` | `TEXT` | Copy nguyên bản |
| 71 | `so_serial_phoi_gcn` | `varchar(255)` | Số serial phôi giấy chứng nhận | `cnhq_certificates.so_serial_phoi_gcn` (+ `serial_phoi_id`) | `VARCHAR(100) UNIQUE` | Lookup `tblserialgcn.id` |
| 72 | `ngay_an_thong_tin` | `date` | Ngày ẩn thông tin GCN trên portal công khai | `cnhq_certificates.ngay_an_thong_tin` | `DATE` | Copy nguyên bản |
| 73 | `ghi_chu_ve_hieu_luc_gcn` | `text` | Ghi chú về hiệu lực GCN (đình chỉ, mở rộng...) | `cnhq_certificates.ghi_chu_ve_hieu_luc_gcn` | `TEXT` | Copy nguyên bản |
| 74 | `gcnthaythe` | `varchar(111)` | Số GCN cũ mà GCN này thay thế | `cnhq_certificates.gcn_thay_the` | `VARCHAR(111)` | Copy nguyên bản |
| 75 | `loai_chung_chi` | `varchar(111)` | Loại chứng chỉ ISO (ghép `#*`) | `cnhq_product_factories.loai_chung_chi` | `VARCHAR(150)` | Tách theo `#*` ghép cặp `sort_order` |
| 76 | `hsgom` | `text` | Danh sách thành phần hồ sơ khách hàng đã nộp | `cnhq_dossiers.hsgom` | `TEXT` | Giữ nguyên hoặc chuẩn hóa thành mảng JSON |
| 77 | `loaihinh_cnhq` | `text` | **Mã S** trong số GCN (`A` = bắt buộc..., lấy từ `tbltensp.ma_s`) | `cnhq_products.ma_loai_hinh_s` | `CHAR(1) DEFAULT 'A'` | Đổi tên tường minh để hết nhầm với `loaihinh_dn_cnhq` |
| 78 | `loaihinh_dn_cnhq` | `text` | Loại hình đề nghị CNHQ (Mới / Mở rộng / Cấp lại) | `cnhq_dossiers.loaihinh_dn_cnhq` | `VARCHAR(100)` | Copy nguyên bản |
| 79 | `hinhthuc` | `text` | Hình thức Combo (`Không Combo` / `Combo 1 phần` / `Combo toàn phần`) | `cnhq_dossiers.hinhthuc_combo` | `ENUM(...)` | Chuẩn hóa giá trị ENUM |
| 80 | `combo_hd` | `text` | Số hợp đồng Combo (cột legacy) | `cnhq_dossiers.combo_hd` | `VARCHAR(100)` | Bảo toàn nguyên trạng |
| 81 | `combo_dg` | `double` | Đơn giá Combo (cột legacy) | `cnhq_dossiers.combo_dg` | `DECIMAL(15,2)` | Chuyển từ `double` sang `DECIMAL` |
| 82 | `ghichu` | `text` | Ghi chú chung hồ sơ / phiếu tiếp nhận | `cnhq_dossiers.ghichu` | `TEXT` | Copy nguyên bản |
| 83 | `qrcode` | `text` | Mã MD5 dùng vẽ QR trên Phiếu tiếp nhận | `cnhq_dossiers.qrcode` | `VARCHAR(64)` | Copy nguyên bản |
| 84 | `trang_thai` | `text` | Trạng thái xử lý hiện hành (24 giá trị thực tế) | `cnhq_products.trang_thai` & `cnhq_approval_batches.trang_thai` | `VARCHAR(80)` | Đồng bộ theo cả sản phẩm & đợt duyệt; bổ sung `cnhq_status_history` |
| 85 | `nguoigiao` | `text` | Họ tên lãnh đạo/cán bộ phân công xử lý | `cnhq_dossiers.nguoigiao` (+ `nguoi_giao_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` |
| 86 | `ngaygiaoxuly` | `date` | Ngày phân công giao xử lý | `cnhq_dossiers.ngay_giao_xu_ly` | `DATE` | Copy nguyên bản |
| 87 | `ngay_hs_hop_le` | `date` | Ngày xác nhận hồ sơ hợp lệ (0 tham chiếu ở VB.NET) | `cnhq_dossiers.ngay_hs_hop_le` | `DATE` | Bảo toàn nguyên trạng |
| 88 | `deadline` | `date` | Hạn xử lý hiện hành | `cnhq_dossiers.deadline` | `DATE` | Copy nguyên bản |
| 89 | `nguoigiaodg` | `text` | Người giao đoàn đánh giá | `cnhq_evaluations.nguoigiaodg` (+ `nguoi_giao_dg_id`) | `VARCHAR(120)` + `INT` | Tạo dòng `cnhq_evaluations` khi có dữ liệu đánh giá |
| 90 | `truongdoan` | `text` | Trưởng đoàn đánh giá / lấy mẫu | `cnhq_evaluations.truongdoan` (+ `truong_doan_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` |
| 91 | `thanhvien` | `text` | Thành viên đoàn đánh giá | `cnhq_evaluations.thanhvien` (+ `thanh_vien_id`) | `VARCHAR(120)` + `INT` | Lookup `tblcanbo.id` |
| 92 | `nguoi_dai_dien` | `text` | Đại diện doanh nghiệp khi đánh giá | `cnhq_evaluations.nguoi_dai_dien` | `VARCHAR(255)` | Copy nguyên bản |
| 93 | `ngaydg` | `date` | Ngày thực hiện đánh giá / lấy mẫu | `cnhq_evaluations.ngay_danh_gia` | `DATE` | Copy nguyên bản |
| 94 | `ngay_hoan_thanh_dg` | `date` | Ngày xác nhận hoàn thành đánh giá | `cnhq_evaluations.ngay_hoan_thanh_dg` | `DATE` | Copy nguyên bản |
| 95 | `email_nxl` | `text` | Email người xử lý | `cnhq_dossiers.email_nxl` | `VARCHAR(120)` | Copy nguyên bản (Web ưu tiên đọc từ `tblcanbo` qua `nguoi_xu_ly_id`) |
| 96 | `email_ntd` | `text` | Email người thẩm định nội bộ | `cnhq_dossiers.email_ntd` | `VARCHAR(120)` | Copy nguyên bản |
| 97 | `email_td` | `text` | Email trưởng đoàn đánh giá | `cnhq_evaluations.email_td` | `VARCHAR(120)` | Copy nguyên bản |
| 98 | `email_tv` | `text` | Email thành viên đoàn đánh giá | `cnhq_evaluations.email_tv` | `VARCHAR(120)` | Copy nguyên bản |
| 99 | `laixe` | `text` | Họ tên lái xe (default `'Không sử dụng xe Trung tâm'`) | `cnhq_evaluations.laixe` (+ `lai_xe_id`) | `VARCHAR(120)` | Copy nguyên bản |
| 100 | `email_lx` | `text` | Email lái xe | `cnhq_evaluations.email_lx` | `VARCHAR(120)` | Copy nguyên bản (cần rà soát vì bug lệch index ở `frmDoanDg`) |
| 101 | `nguoidexuat` | `text` | Người đề xuất thành lập đoàn đánh giá | `cnhq_evaluations.nguoidexuat` (+ `nguoi_de_xuat_id`) | `VARCHAR(120)` | Lookup `tblcanbo.id` |
| 102 | `phutrachbp` | `text` | Phụ trách bộ phận ký phiếu đề xuất đoàn ĐG | `cnhq_evaluations.phutrachbp` (+ `phu_trach_bp_id`) | `VARCHAR(120)` | Lookup `tblcanbo.id` |
| 103 | `hinh_thuc_nop_hs` | `text` | Hình thức nộp hồ sơ (Trực tiếp / Bưu điện) | `cnhq_dossiers.hinh_thuc_nop_hs` | `VARCHAR(50)` | Copy nguyên bản |
| 104 | `Chọn` | `tinyint(1)` | Cờ chọn sản phẩm khi thao tác hàng loạt trên lưới | `cnhq_products.is_selected` | `TINYINT(1)` | Bỏ ký tự tiếng Việt có dấu; trên Web xử lý bằng UI state |
| 105 | `Tick` | `tinyint(1)` | Cờ tick dòng trên lưới | `cnhq_products.is_ticked` | `TINYINT(1)` | Bảo toàn để tương thích |
| 106 | `cap_gcn` | `tinyint(1)` | Cờ sản phẩm được cấp GCN (`1=Có`, `0=Không`) | `cnhq_products.cap_gcn` | `TINYINT(1)` | Copy nguyên bản |
| 107 | `cap_tbp` | `tinyint(1)` | Cờ sản phẩm có xuất TBP (`1=Có`, `0=Không`) | `cnhq_products.cap_tbp` | `TINYINT(1)` | Copy nguyên bản |
| 108 | `idpheduyet` | `text` | Mã nhóm đợt đề nghị phê duyệt/TBP | `cnhq_approval_batches.batch_code` | `VARCHAR(64) UNIQUE` | Tạo 1 batch cho mỗi cặp `(so_ho_so, idpheduyet)` khác rỗng |
| 109 | `dadoc` | `tinyint(1)` | Cờ người nhận đã mở xem hồ sơ (`0`=chưa đọc, in đậm) | `cnhq_approval_batches.is_read` | `TINYINT(1)` | Copy nguyên bản (Web có thể bổ sung read-receipt theo user) |
| 110 | `last_edit` | `text` | Người chỉnh sửa dữ liệu gần nhất (cũng làm chốt kiểm tra NTĐ) | `cnhq_products.last_edit` & `cnhq_approval_batches.last_edit` | `VARCHAR(120)` | Tách rõ không lạm dụng lưu tên LĐ luân chuyển như ở `frmLuanChuyen` |
| 111 | `stt` | `int(11)` | Số thứ tự sản phẩm trong hồ sơ | `cnhq_products.stt` | `INT NOT NULL` | Bảo toàn thứ tự; chuẩn hóa lại nếu phát hiện trùng STT |
| 112 | `ghichuupdate` | `text` | Ghi chú cập nhật/bảo trì (0 tham chiếu ở VB.NET) | `cnhq_approval_batches.ghichu_update` | `TEXT` | Bảo toàn nguyên trạng |
| 113 | `so_lan_thu_hoi_pd` | `int(2)` | Số lần thu hồi phê duyệt | `cnhq_approval_batches.so_lan_thu_hoi_pd` | `INT DEFAULT 0` | Copy nguyên bản (Web sẽ tăng đúng `+1` khi thu hồi) |
| 114 | `nhac_nho` | `tinyint(4)` | Số lần NXL bị nhắc lỗi PPP/TL/HS khi chuyển TĐNB | `cnhq_approval_batches.nhac_nho` | `TINYINT UNSIGNED` | Copy nguyên bản |
| 115 | `ngay_luan_chuyen` | `date` | Ngày luân chuyển hồ sơ giữa các đơn vị | `cnhq_dossiers.ngay_luan_chuyen` | `DATE` | Copy nguyên bản |
| 116 | `dai_dien_lay_mau` | `text` | Đại diện doanh nghiệp tham gia lấy mẫu PT7 | `cnhq_evaluations.dai_dien_lay_mau` | `VARCHAR(255)` | Copy nguyên bản |
| 117 | `nhanhieu` | `text` | Nhãn hiệu / thương hiệu sản phẩm | `cnhq_products.nhanhieu` | `VARCHAR(255)` | Copy nguyên bản |
| 118 | `created` | `timestamp` | Thời điểm tạo dòng | `cnhq_dossiers.created_at` & `cnhq_products.created_at` | `TIMESTAMP` | Dossier lấy `MIN(created)`; product giữ nguyên `created` |
| 119 | `tra_kq_tai` | `text` | Địa điểm trả kết quả (MB/MN/MT) | `cnhq_dossiers.tra_kq_tai` | `VARCHAR(100)` | Copy nguyên bản |
| 120 | `hinh_thuc_tra` | `text` | Hình thức trả kết quả (Trực tiếp / CPN) | `cnhq_dossiers.hinh_thuc_tra` | `VARCHAR(100)` | Chuẩn hóa thống nhất chữ hoa/thường (`Trả trực tiếp`) |
| 121 | `deadline_new` | `date` | Hạn xử lý đề nghị gia hạn mới | `cnhq_dossiers.deadline_new` | `DATE` | Copy nguyên bản (Web reset về `NULL` sau khi duyệt/từ chối) |
| 122 | `time_gui_tdtt` | `timestamp` | Thời điểm LĐ đơn vị chuyển hồ sơ lên TĐTT | `cnhq_approval_batches.time_gui_tdtt` | `DATETIME` | Copy nguyên bản |
| 123 | `trang_thai_json` | `longtext (JSON)` | Lịch sử trạng thái JSON (0 tham chiếu ở VB.NET) | `cnhq_approval_batches.trang_thai_json` | `JSON` | Copy nguyên trạng; Web cập nhật song song với `cnhq_status_history` |
| 124 | `so_lan_chuyen_tdnb` | `int(11)` | Số lần chuyển thẩm định nội bộ | `cnhq_approval_batches.so_lan_chuyen_tdnb` | `INT DEFAULT 0` | Copy nguyên bản (Web sẽ tăng đúng `+1` mỗi lần chuyển TĐNB) |
| 125 | `updated` | `timestamp` | Thời điểm cập nhật cuối | `cnhq_dossiers.updated_at` & `cnhq_products.updated_at` | `TIMESTAMP` | Dossier lấy `MAX(updated)`; product giữ nguyên `updated` |
| 126 | `sync_status` | `tinyint(1)` | Trạng thái đồng bộ Portal (`0`=Chưa, `1`=Rồi, `2`=Lỗi) | `cnhq_certificates.sync_status` | `TINYINT(1)` | Bảo toàn 100% logic trigger `trg_tblcnhq_sync_reset` (58 cột) |
| 127 | `synced_at` | `datetime` | Thời điểm đồng bộ Portal thành công gần nhất | `cnhq_certificates.synced_at` | `DATETIME` | Copy nguyên bản |
| 128 | `sync_error` | `text` | Lý do lỗi đồng bộ Portal gần nhất | `cnhq_certificates.sync_error` | `TEXT` | Copy nguyên bản |
| 129 | `synced_gcn` | `varchar(255)` | Số GCN đã đồng bộ sang DB đích | `cnhq_certificates.synced_gcn` | `VARCHAR(255)` | Copy nguyên bản |

---

## 4. Phân loại các bảng khác trong `db_phongchungnhan.sql` (34 bảng & 2 View còn lại)

| Nhóm bảng | Danh sách bảng / View | Trạng thái sử dụng | Phương án với Web App mới |
|---|---|---|---|
| **Danh mục đang dùng** | `tblcanbo`, `tbldn1`, `tbldn2`, `tbldn3`, `tblcode`, `tbltensp`, `tblnhomsp`, `tblqcvn`, `tblhsx1`, `tblchungchi`, `tblloaicc`, `tbldvdk`, `tblserialgcn`, `tblletet`, `tbltbp`, `tblpt7`, `tblttbs` | Đang hoạt động | Giữ nguyên bảng cũ cho VB.NET; Web App có thể đọc trực tiếp danh mục (hoặc bổ sung bảng `sys_*` cho RBAC/Auth mới mà không sửa cấu trúc `tbl*`). Riêng `tbldn3.id2` (`text`) cần cast/validate kiểu số ở PHP khi query. |
| **Nghiệp vụ phụ đang dùng** | `tblbaophi`, `tblykienxl`, `tblluanchuyen`, `tbllaymau`, `tbllaymau2`, `tbllog`, `tblcauhinh`, `tblconfig`, `tb_bo_dem_so` | Đang hoạt động | `tblbaophi` -> chuẩn hóa thành `cnhq_fee_notice_items`; `tblykienxl` -> dùng tiếp hoặc ánh xạ qua `legacy_cnhq_id`; `tb_bo_dem_so` -> mở rộng bằng `cnhq_counters` (khi dual-run vẫn cập nhật `tb_bo_dem_so` cho năm >=2027 để VB.NET không cấp trùng số hồ sơ!). |
| **Bảng cũ / Trùng lặp** | `tblthongbaophi` (chỉ dùng cho `frmBaogia` & `frmTbp` cũ), `tblmau`, `version_tn` (chỉ phục vụ auto-update & template `.docx` của app desktop VB.NET) | Legacy / Desktop-only | Không đưa vào lõi Web App (Web lưu template ở thư mục file server `storage/templates/`). Giữ nguyên trong DB cho đến ngày tắt VB.NET. |
| **Bảng chết (0 tham chiếu)** | `tblkh`, `tblnmsx`, `tblpt5`, `tbltest`, `tbltimeline` | Không dùng trong VB.NET | Không migrate (`tbltimeline` nên tham khảo để số hóa cấu hình số ngày deadline vào `cnhq_settings` thay vì hardcode!). |
| **View kiểm tra lủng số** | `vw_canh_bao_lung_so_gcn`, `vw_canh_bao_lung_so_tbp` | DB Admin View | Có bug nhỏ trong SQL dump (`> 11` thay vì `> 1` ở `vw_canh_bao_lung_so_tbp` và thừa `)` ở `vw_canh_bao_lung_so_gcn`). Trên Web App tạo API kiểm tra lủng số chuẩn xác trên `cnhq_certificates` và `cnhq_fee_notices`. |

---

## 5. Chiến lược Chuyển đổi Dữ liệu & Cutover (ĐÃ CHỐT: ETL Idempotent, BỎ Dual-Write)

> **Quyết định đã chốt:** **BỎ hoàn toàn cơ chế Dual-Write và Cron đồng bộ 2 chiều** để giảm độ phức tạp và rủi ro xung đột trên Shared Hosting. Hệ thống mới chạy độc lập hoàn toàn trên hệ bảng `cnhq_*` & `sys_*`.

1. **Nguyên tắc bất di bất dịch:** Không chạy `ALTER TABLE`, `DROP TABLE`, không thay đổi trigger `trg_tblcnhq_sync_reset` hay stored procedure `sp_LuuTiepNhanCNHQ` trên các bảng `tbl*` cũ.
2. **Nạp & Kiểm thử dữ liệu qua Script ETL (`new_webapp/backend/cli/migrate_tblcnhq.php`):**
   - Chạy theo lô 500 dòng/batch trong Transaction PDO, idempotent tuyệt đối theo `legacy_cnhq_id` và `legacy_baophi_id`.
   - Hỗ trợ chạy trên bản sao dữ liệu thật (CLI hoặc trình duyệt có secret token) để nghiệp vụ UAT nhiều lần.
   - Mọi bản ghi dữ liệu lệch chuẩn được ghi log vào `cnhq_migration_anomalies` và xuất báo cáo đối soát 100% số lượng hồ sơ, sản phẩm, số GCN, tổng tiền TBP.
3. **Cắt chuyển chính thức (Cutover):**
   - Khóa đăng nhập WinForms VB.NET → chạy `migrate_tblcnhq.php` lần cuối → đối soát số liệu khớp 100% và kiểm tra `cnhq_counters` → mở vận hành chính thức Web App cho cả 3 miền và giữ `tblcnhq` làm bản lưu trữ chỉ đọc (archive).
