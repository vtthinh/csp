# CNHQ Web App — Hướng dẫn Cài đặt, Chạy ETL & Kiểm thử Local

> **Lưu ý an toàn:** Toàn bộ cấu trúc mới dùng tiền tố `cnhq_*` và `sys_*`. Không chỉnh sửa/xóa bảng `tbl*` cũ và không chạm vào mã nguồn `old_vbnet/`.

---

## 1. Import cấu trúc Database mới & Seed RBAC

Trên **phpMyAdmin** (hoặc MySQL CLI / Laragon) chọn cơ sở dữ liệu bản sao `db_phongchungnhan` rồi chạy lần lượt 2 file:

```bash
mysql -u root -p db_phongchungnhan < new_webapp/backend/database/01_cnhq_schema.sql
mysql -u root -p db_phongchungnhan < new_webapp/backend/database/02_seed_rbac.sql
```

- `01_cnhq_schema.sql`: Tạo 16 bảng `cnhq_*` + 6 bảng `sys_*`.
- `02_seed_rbac.sql`: Nạp 9 vai trò, 89 mã quyền, cấu hình mặc định (PT3 `+5 năm - 1 ngày`, PT7 `NULL`, PT1/PT5 ngừng sử dụng) và tự động ánh xạ 16 cờ phân quyền của `tblcanbo` sang `sys_*`.

---

## 2. Cấu hình kết nối DB & Secret Token Backend

Copy file mẫu cấu hình:

```bash
cp new_webapp/backend/config/config.local.example.php new_webapp/backend/config/config.local.php
```

Mở `new_webapp/backend/config/config.local.php` và điền thông tin MySQL thực tế (`host`, `port`, `database`, `username`, `password`) cùng `migrate_secret_token` (chuỗi bí mật dùng để chạy ETL qua trình duyệt).

---

## 3. Chạy thử Script Convert dữ liệu (`migrate_tblcnhq.php`)

Script hoàn toàn **idempotent** theo `legacy_cnhq_id` & `legacy_baophi_id` (có thể chạy lại nhiều lần để kiểm thử mà không trùng dữ liệu):

### Cách A — Chạy qua CLI (khuyến nghị khi dữ liệu lớn):
```bash
php new_webapp/backend/cli/migrate_tblcnhq.php --batch-size=500
```

### Cách B — Chạy qua Trình duyệt (trên Laragon hoặc Shared Hosting):
Truy cập (thay `YOUR_SECRET_TOKEN` đúng với `config.local.php`):
```text
http://127.0.0.1:8080/cli/migrate_tblcnhq.php?token=YOUR_SECRET_TOKEN
```
*(Thêm `&format=json` nếu muốn xem báo cáo dạng JSON).*

Sau khi chạy xong, kiểm tra:
- Báo cáo đối soát in ra: số lượng `Hồ sơ`, `Sản phẩm`, `GCN chính thức`, `Tổng tiền TBP (Tick=1)` phải báo **KHỚP 100%**.
- Các bản ghi dữ liệu cũ lệch chuẩn (ngày tháng text sai định dạng, lệch số phần tử `#*`, trùng STT...) xem tại bảng `cnhq_migration_anomalies`.
- Bộ đếm nguyên tử đã khởi tạo xem tại bảng `cnhq_counters`.

---

## 4. Chạy thử Backend PHP + Frontend Vue 3 trên máy Local

### 4.1. Khởi chạy Backend PHP (Port `8080`)
- **Cách 1 (PHP built-in server):**
  ```bash
  php -S 127.0.0.1:8080 -t new_webapp/backend/public
  ```
  Kiểm tra API sống: mở `http://127.0.0.1:8080/api/v1/health`.
- **Cách 2 (Laragon / XAMPP):** Trỏ VirtualHost hoặc symlink `public_html/api` tới `new_webapp/backend/public` (đã có sẵn `backend/public/.htaccess`), và chỉnh `proxy['/api'].target` trong `new_webapp/frontend/vite.config.js` nếu dùng port khác `8080`.

### 4.2. Khởi chạy Frontend Vue 3 (Port `5173`)
```bash
cd new_webapp/frontend
npm install
npm run dev
```

Mở trình duyệt tại **`http://localhost:5173/login`**:
1. Đăng nhập bằng tài khoản email & mật khẩu **MD5 hiện có trong `tblcanbo`** (chỉ tài khoản `trangthai = 'Enable'` mới được vào).
2. Nếu tài khoản đang dùng mật khẩu mặc định (`Pcn@12345` hoặc `cnhq@12345`), hệ thống sẽ tự mở modal yêu cầu đổi mật khẩu.
3. Kiểm tra Sidebar menu tự động ẩn/hiện đúng theo vai trò + 16 cờ phân quyền của tài khoản; thử gõ trực tiếp URL không có quyền (VD `/admin/users` bằng tài khoản thường) để xác nhận chuyển sang trang **403 Forbidden**.

---

## 5. Triển khai lên Shared Hosting (Không cần Composer CLI)

1. Build tĩnh Frontend trên máy local:
   ```bash
   cd new_webapp/frontend && npm run build
   ```
2. Upload toàn bộ nội dung trong `new_webapp/frontend/dist/` vào `public_html/`, kèm file `.htaccess` (copy từ `new_webapp/.htaccess.root.example`).
3. Upload `new_webapp/backend/` lên hosting:
   - Đặt thư mục `backend/src`, `backend/config`, `backend/storage`, `backend/cli` **bên ngoài `public_html/`** (VD `/home/user/cnhq_backend/`).
   - Đặt `backend/public/index.php` và `backend/public/.htaccess` vào `public_html/api/` (chỉnh lại đường dẫn `require_once` trong `index.php` trỏ ra `/home/user/cnhq_backend/`).
   - Bật `'secure' => true` và `'debug' => false` trong `config.local.php`.
