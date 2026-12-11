# Hướng dẫn Triển khai Shared Hosting, Kiểm thử UAT & Cắt chuyển chính thức (Cutover)

> Tài liệu này tổng hợp đầy đủ quy trình đóng gói deploy lên Shared Hosting (Apache/cPanel/DirectAdmin), kiểm thử thực tế (UAT), ngày cắt chuyển chính thức tắt hẳn WinForms, và phương án Rollback 15 phút.

---

## 1. Yêu cầu môi trường Shared Hosting
- **PHP:** `8.1.0` trở lên (không cần Composer CLI).
- **PHP Extensions bắt buộc bật:** `pdo_mysql`, `zip`, `mbstring`, `json`.
- **Database:** MariaDB `10.11+` hoặc MySQL `8.0+` (InnoDB, `utf8mb4_unicode_ci`).
- **Apache:** bật `mod_rewrite` (để `.htaccess` định tuyến Vue SPA & `/api/v1/*`).

---

## 2. Đóng gói 1 lệnh & Upload lên Shared Hosting

1. Chạy script đóng gói trên máy local:
   ```bash
   chmod +x new_webapp/build_shared_hosting.sh
   ./new_webapp/build_shared_hosting.sh
   ```
2. Toàn bộ mã nguồn production sạch (đã tự loại trừ `node_modules`, `config.local.php` local và bảo vệ thư mục nội bộ bằng `.htaccess`) nằm tại:
   `new_webapp/dist_deploy/public_html/`
3. Nén `public_html/` và giải nén trực tiếp vào `public_html/` của Hosting.
4. Sao chép `public_html/api/config/config.local.example.php` thành `public_html/api/config/config.local.php` và điền:
   - Thông tin DB (`host`, `port`, `name`, `user`, `pass`).
   - `app.debug => false`.
   - `security.cookie_secure => true` (khi chạy HTTPS).
   - `security.migrate_secret_token` = chuỗi ngẫu nhiên tối thiểu 32 ký tự.
5. Cấp quyền ghi `775` cho 2 thư mục:
   - `public_html/api/storage/logs`
   - `public_html/api/storage/templates`

---

## 3. Cài đặt cấu trúc bảng mới & Chuyển đổi dữ liệu

> **An toàn 100%:** Không sửa/xóa bất kỳ bảng `tbl*` cũ nào của WinForms.

1. Khởi tạo 16 bảng `cnhq_*` + 6 bảng `sys_*` & tự ánh xạ quyền từ `tblcanbo`:
   ```bash
   php api/cli/install_schema.php
   ```
2. Chạy ETL chuyển đổi toàn bộ `tblcnhq` + `tblbaophi` sang `cnhq_*` (chế độ Bulk Multi-Row, chạy lại an toàn không trùng lặp):
   ```bash
   php api/cli/migrate_tblcnhq.php --batch-size=500
   ```
   *(Hoặc gọi qua trình duyệt khi Hosting không có SSH: `https://domain/api/cli/migrate_tblcnhq.php?token=YOUR_SECRET_TOKEN&batch_size=500`)*
3. Chạy kiểm tra đối soát & stress-test bộ đếm nguyên tử (`SELECT ... FOR UPDATE`):
   ```bash
   php api/cli/reconcile_report.php
   php api/cli/stress_test_counters.php --workers=10 --per-worker=10
   ```

---

## 4. Upload Bộ Biểu mẫu Word (`.docx`) thực tế
Đăng nhập tài khoản `SUPER_ADMIN` → Menu **Quản trị hệ thống → Đối soát & Mẫu Word (`/admin/cutover`)** → Tab **Quản lý File mẫu Word (.docx)**:
- Tải lên trực tiếp các file mẫu thật (`bm01.docx`, `gcn_tt14_2026.docx`, `gcn_legacy.docx`, `eval_pdx.docx`, `eval_khdg.docx`, `eval_qdct.docx`, `eval_bblv.docx`, `eval_bcdg.docx`).
- Trong từng dòng đã liệt kê đầy đủ danh sách mã `#placeholder` để dán vào file mẫu Word của đơn vị.

---

## 5. Checklist UAT trước ngày Cutover
- [ ] Kiểm tra đăng nhập & phạm vi dữ liệu (`ALL` / `REGION` / `OWN`) cho từng nhóm vai trò: Tiếp nhận, Chuyên viên XL (`OWN`), Thẩm định NB, LĐĐV, TĐTT, LĐTT, Kế toán, Quản trị DM.
- [ ] Test trọn vòng đời 1 hồ sơ PT3 (tạo mới → tiếp nhận → phân công → TĐNB → PDNB → TĐTT cấp số GCN/TBP → xác nhận nộp phí + HĐ → gán phôi → xác nhận trả GCN) và 1 hồ sơ PT7 (gồm bảng lấy mẫu `tbllaymau2` & ngày hết hạn = `NULL`).
- [ ] Đối chiếu file Word xuất ra: Phiếu tiếp nhận, Báo giá, Thông báo nộp tiền (TK MSB Hà Nội), Giấy chứng nhận (mẫu cũ & TT14/2026).
- [ ] Đối chiếu Báo cáo Kế toán (tổng tiền không bị nhân bản) & Báo cáo HS chưa cấp GCN 3 miền & Cảnh báo lủng số.
- [ ] Chạy `stress_test_counters.php` đạt **0 trùng số, 0 lủng số**.

---

## 6. Kịch bản Cắt chuyển chính thức (Cutover — Không Dual-Write)
1. **Thông báo ngừng nhận thao tác trên WinForms** (VD: 18:00 cuối ngày).
2. **Sao lưu toàn bộ CSDL MySQL (`mysqldump`)** trước khi cắt chuyển.
3. Chạy lại ETL lần cuối để hút sạch các hồ sơ phát sinh trong ngày cuối từ `tblcnhq` & `tblbaophi`:
   ```bash
   php api/cli/migrate_tblcnhq.php --batch-size=500
   ```
4. Chạy `php api/cli/reconcile_report.php` (hoặc mở `/admin/cutover` trên Web) xác nhận **4/4 chỉ số KHỚP 100%** (Hồ sơ, Sản phẩm, GCN chính thức, Tổng tiền TBP) và `cnhq_counters` đã đồng bộ đúng số lớn nhất năm hiện hành.
5. Chuyển người dùng sang vận hành 100% trên Web App; giữ bảng `tblcnhq` cũ ở chế độ lưu trữ lịch sử chỉ đọc.

### Phương án Rollback nhanh (15 phút nếu có sự cố bất ngờ)
- Vì toàn bộ bảng `tbl*` cũ (`tblcnhq`, `tblbaophi`, `tblcanbo`, danh mục...) chưa hề bị chỉnh sửa cấu trúc hay xóa dữ liệu, chỉ cần khóa truy cập Web App tạm thời (bảo trì) và cho phép WinForms chạy lại ngay trên bảng `tblcnhq` gốc.
