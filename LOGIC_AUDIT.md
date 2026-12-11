# Báo cáo Kiểm toán Logic Nghiệp vụ, Bảo mật & Toàn vẹn Dữ liệu (`LOGIC_AUDIT.md`)

> **Mục đích:** Liệt kê toàn bộ lỗi logic nghiệp vụ, sai sót tính toán, lỗ hổng bảo mật, race condition, thiếu ràng buộc validate, lỗi xử lý ngày tháng/trạng thái và code thừa/mâu thuẫn phát hiện trong toàn bộ mã nguồn VB.NET (`old_vbnet/ChungNhanTools/`) và SQL (`db_phongchungnhan.sql`).
> **Cách duyệt:** Mỗi mục đều có **Phương án sửa chuẩn xác** và ô kiểm duyệt `[ ] Duyệt sửa trên Web App` để anh/chị xác nhận trước khi bước sang giai đoạn lập trình.

---

## Tóm tắt tổng quan theo mức độ nghiêm trọng

| Mức độ | Nhóm vấn đề chính | Số mục phát hiện |
|---|---|---:|
| **CRITICAL (Nghiêm trọng)** | SQL Injection toàn hệ thống, leo thang đặc quyền (`mnuPhanQuyen`), lộ mật khẩu/DB/AES/SMTP, Race Condition cấp số GCN/TBP/Hồ sơ/Phôi/Code, Cartesian Join nhân gấp N lần doanh thu báo cáo | 12 |
| **HIGH (Cao)** | Lỗi ghi đè MST (`frmAddDoanhNghiep`), mất hóa đơn PT7 (`frmAddTkhq`), `Me.Close()` trong vòng lặp `frmHoaDon`, lỗi không tính phí lần đầu chuyển TĐNB, bỏ qua bước thẩm định, mất lịch sử `tblykienxl`, lệch thứ tự lưu lấy mẫu PT7, lỗi `Double` & locale trong tính phí, lỗi tính hạn GCN/Deadline | 19 |
| **MEDIUM (Trung bình)** | Thiếu đồng bộ thông tin chung nhiều SP, sai format/regex mã HS, `BtTL` xóa mã PT1, `frmCombo` kẹt `cap_tbp=0`, lỗi tick phiếu tiếp nhận, lỗi xuất Word/PDF, lỗi lệch index email lái xe, lỗi `FIND_IN_SET` tra cứu QCVN, lỗi view lủng số | 16 |
| **LOW / CLEANUP (Thấp / Dọn dẹp)** | Hardcode tên cá nhân, biến global dùng chung gây race, file/form/hàm chết (`Dead Code`), sai chính tả tiếng Anh trên GCN (`lottery`), bug UI/resource leak | 9 |

---

## Phần 1: Lỗi Bảo mật & Kiểm soát Truy cập (Security & Auth)

### `AUD-SEC-01` [CRITICAL] SQL Injection diện rộng trên ~99% truy vấn SQL
- **Vị trí:** Toàn bộ 46+ file `.vb` đọc/ghi DB; đặc biệt nguy hiểm tại `frmLogin.vb:35-39` (bypass đăng nhập qua `cbusername`/`txtpassword`), `frmExport.vb:3-5` (cho phép chạy câu SQL bất kỳ), `frmTiepNhan.vb:831-860` (lấy thẳng tên cột Excel ghép vào `INSERT`), `frmAddDoanhNghiep.vb:8-14`, `FrmCode.vb:17,52,94,110`, `frmBaoPhi.vb`, `frmPheDuyet.vb`, `frmYKien1.vb`, `frmYKien2.vb`.
- **Chi tiết:** Các truy vấn đều dùng nội suy chuỗi `$"..."`. Ngay cả hàm `X2NhayDon()` (`modPublic.vb:571`) chỉ thay `'` thành `''`, vẫn bị vượt qua trên MySQL bằng ký tự `\` và bị bỏ quên ở đa số chỗ. Ngoài ra `dbMySql.vb:174` dùng `.Replace("'NULL'", "NULL")` có thể phá vỡ chuỗi dữ liệu hợp lệ.
- **Đề xuất sửa trên Web App:** 100% truy vấn PHP Backend bắt buộc dùng **PDO Prepared Statements** (`PDO::ATTR_EMULATE_PREPARES => false`), whitelist tên cột/sort/filter tuyệt đối; loại bỏ hoàn toàn tính năng chạy SQL tự do (`frmExport.vb`), thay bằng các báo cáo có tham số an toàn.
- `[ ] Duyệt sửa trên Web App`

### `AUD-SEC-02` [CRITICAL] Lỗ hổng leo thang đặc quyền tại `frmPhanQuyenGv` & tài khoản `Disable` vẫn đăng nhập được
- **Vị trí:** `frmMain.vb:1037-1040`, `frmPhanQuyenGv.vb:1-25`, `frmLogin.vb:8, 35-39`.
- **Chi tiết:**
  1. Menu `mnuPhanQuyen` mở `frmPhanQuyenGv` **không kiểm tra bất kỳ quyền nào** → mọi chuyên viên thường đều mở được và tự bật `quyengv = 1`, `quyenpd = 1` cho chính mình hoặc tắt quyền lãnh đạo (checkbox gửi email thông báo trên form này cũng không có code chạy và không ghi `tbllog`).
  2. `frmLogin.vb:35-39` không có điều kiện `AND trangthai = 'Enable'` (chỉ lọc khi đổ dropdown ở dòng 8 nhưng `cbusername` cho phép gõ tay) → tài khoản đã bị vô hiệu hóa vẫn đăng nhập bình thường.
  3. Biến toàn cục `level` trong `modPublic.vb:36` khởi tạo mặc định `= 0` (Admin!).
- **Đề xuất sửa trên Web App:** Mọi API đều xác thực qua Session/JWT + Middleware kiểm tra `trangthai = 'Enable'` và quyền chi tiết tại Backend (không chỉ ẩn nút ở Frontend). Chặn tuyệt đối quyền tự sửa phân quyền trừ `SUPER_ADMIN` và bắt buộc ghi Audit Log cho mọi thay đổi quyền.
- `[ ] Duyệt sửa trên Web App`

### `AUD-SEC-03` [CRITICAL] Mật khẩu lưu MD5 không salt, Hardcode Secrets & truyền tải không SSL
- **Vị trí:** `frmLogin.vb:35, 79-81`, `frmCanbo.vb:154,183`, `dbMySql.vb:18-38`, `modSendMail.vb:14-15`, `modQRCode.vb:10`, `modGemboxDoc.vb:225`, `modGemboxExcel.vb:101`.
- **Chi tiết:**
  - Mật khẩu trong `tblcanbo.password` dùng `MD5()` không salt; mật khẩu lưu trên máy trạm ở dạng **plaintext trong Registry** (không xóa khi bỏ tick).
  - Hardcode IP/User/Pass MySQL trong `dbMySql.vb` với `SSLMode=None`; hardcode App Password Gmail (`tqcpkd@gmail.com`) trong `modSendMail.vb`; hardcode AES Passphrase trong `modQRCode.vb`; hardcode license key GemBox.
  - Auto-update (`modeCheckUpdate.vb:35-38`, `modZip.vb:17`) tải `.exe` qua kết nối không SSL, không verify hash/chữ ký và bị lỗ hổng **Zip Slip** (`Path.Combine` không kiểm tra `..`).
- **Đề xuất sửa trên Web App:**
  - Tạo bảng `sys_user_auth` (giữ nguyên `tblcanbo.password` cho VB.NET chạy song song) dùng `password_hash(..., PASSWORD_ARGON2ID)` (hoặc `PASSWORD_BCRYPT`). Lần đầu user đăng nhập Web sẽ đối chiếu MD5 cũ (nếu chưa có bản ghi `sys_user_auth`) rồi tự động nâng cấp lên hash bảo mật + ép đổi mật khẩu nếu đang dùng mật khẩu mặc định (`Pcn@12345`/`cnhq@12345`, đồng thời cấm đặt lại mật khẩu mới trùng mật khẩu mặc định).
  - Đưa toàn bộ DB credentials, SMTP password, QR API key/secret vào file cấu hình `.env` / `config.local.php` nằm ngoài `public_html` (không commit vào Git).
  - Bắt buộc HTTPS trên hosting, cấu hình `HttpOnly; Secure; SameSite=Lax` cho session cookie và chống CSRF.
- `[ ] Duyệt sửa trên Web App`

### `AUD-SEC-04` [HIGH] Lỗ hổng phân quyền & lộ dữ liệu liên miền tại các form nghiệp vụ/danh mục
- **Vị trí:** `frmMain.vb:121`, `frmTraCuuHs.vb:111-113`, `frmReport.vb:8,124`, `FrmReportHsChuaCapGcn.vb`, `frmExportToPcn.vb`, `frmHangSanXuat.vb`, `frmDvdk.vb`, `frmLeTet.vb`, `frmQcvn1.vb:23`, `frmTiepNhanEdit1.vb:53,84,506-512`, `frmDoanDg.vb`, `frmLaymau.vb`, `frmPheDuyet.vb:173`.
- **Chi tiết:**
  - `frmMain.vb:121`: Chế độ `OptAll` cho chuyên viên không kèm điều kiện miền/NXL ở nhánh `OR trang_thai IN ('Hoàn thành',...)` → xem được hồ sơ hoàn thành của cả 3 miền.
  - `frmTraCuuHs.vb`: Không kiểm tra quyền; chọn `"Tât cả"` (lỗi chính tả) xuất Excel 55 trường của toàn quốc.
  - `frmQcvn1.vb:23`: Dùng nhầm `quyensp` thay vì `quyenqc` (`quyenqc`, `quyendvdk`, `quyenhsx` bị bỏ quên hoàn toàn, không dùng ở đâu).
  - `frmTiepNhanEdit1.vb:84`: Ghi đè `btDn.Enabled = True` phá bỏ dòng 53 `btDn.Enabled = quyenxl`.
  - `frmMain.vb:90-100`, `frmTiepNhan.vb:449`, `frmTiepNhanEdit1.vb:489,503,523`, `frmBaoPhi.vb:283`: **Hardcode tên `"Vũ Trọng Thinh"`** để mở khóa toàn bộ quyền hệ thống/bỏ qua khóa cột.
  - `frmCanbo.vb:143-150`: Gán thẳng vào biến global `modPublic.ma_i` khi thêm/sửa cán bộ khác → làm đổi miền làm việc của chính Admin đang đăng nhập!
- **Đề xuất sửa trên Web App:** Áp dụng hệ thống RBAC tập trung theo [RBAC_MATRIX.md](file:///Users/vtthinh/dev/CSP/RBAC_MATRIX.md), loại bỏ 100% hardcode tên cá nhân (thay bằng vai trò `SUPER_ADMIN` và cờ phân quyền dữ liệu theo phạm vi miền `data_scope`).
- `[ ] Duyệt sửa trên Web App`

---

## Phần 2: Race Condition khi nhiều người thao tác đồng thời

### `AUD-RACE-01` [CRITICAL] Race Condition khi cấp Số GCN (`so_gcn`) và Số Thông báo phí (`so_thong_bao_nop_tien`)
- **Vị trí:** `frmPheDuyet.vb:32-38, 61, 65, 142, 147, 157`.
- **Chi tiết:**
  - `last_nnnn` và `last_tbp` được đọc bằng `SELECT SUBSTRING(MAX(...))` **ngay lúc mở form (`Form_Load`)** vào biến cục bộ, rồi mới ghi vào DB lúc bấm Phê duyệt — không Transaction, không khóa hàng. Nếu 2 cán bộ TĐTT mở 2 hồ sơ cùng miền song song (hoặc để form mở lâu), cả 2 sẽ sinh **trùng số GCN / trùng số TBP** (gây lỗi `Duplicate entry` trên `uq_so_gcn` hoặc ghi trùng số TBP làm hỏng công nợ).
  - Thêm lỗi **so sánh chuỗi `MAX()`**: `SUBSTRING(MAX(so_gcn), 2, 4)` sẽ sai hoàn toàn nếu số vượt 9999 (`'9999' > '10000'`).
- **Đề xuất sửa trên Web App:** Tuyệt đối không sinh số trên giao diện. Chỉ cấp số bên trong **PDO Transaction** tại thời điểm bấm Phê duyệt bằng bảng `cnhq_counters` + `SELECT current_value FROM cnhq_counters WHERE counter_key = ? AND nam = ? FOR UPDATE`, đồng thời đặt `UNIQUE KEY` cho `cnhq_certificates.so_gcn` và `cnhq_fee_notices.so_thong_bao_nop_tien`.
- `[ ] Duyệt sửa trên Web App`

### `AUD-RACE-02` [CRITICAL] Race Condition & va chạm mã `idpheduyet` theo giây client
- **Vị trí:** `frmChuyenTDNB.vb:113-114, 125, 133`; `frmTiepNhanEdit1.vb:1110, 1200`; `frmPheDuyet.vb:235`.
- **Chi tiết:** `idpheduyet` sinh bằng đồng hồ máy trạm `yyyyMMdd-HHmmss` (độ phân giải 1 giây; nhóm 2 cộng `+1s`). Hai NXL bấm chuyển TĐNB cùng giây sẽ tạo trùng `idpheduyet` cho 2 hồ sơ khác nhau. Nghiêm trọng hơn: nhiều câu `UPDATE`/`INSERT` về sau lọc **chỉ theo `WHERE idpheduyet = '...'` không kèm `so_ho_so`** → thu hồi/phê duyệt hồ sơ này làm hỏng hồ sơ của người khác!
- **Đề xuất sửa trên Web App:** Sinh `batch_id` bằng `AUTO_INCREMENT` và `batch_code` bằng UUID/ULID hoặc `BATCH-{so_ho_so_clean}-{seq}` (`UNIQUE`) trên server; mọi truy vấn luôn lọc theo cả `dossier_id` và `batch_id`.
- `[ ] Duyệt sửa trên Web App`

### `AUD-RACE-03` [CRITICAL] Race Condition khi cấp Số hồ sơ (luồng <2027), STT sản phẩm & `LAST_INSERT_ID`
- **Vị trí:** `frmTiepNhan.vb:65, 69, 448-464`, `frmCopySp.vb:14, 26`, `frmDn1.vb:15`, `frmTenSpMoi.vb:11`.
- **Chi tiết:**
  - Luồng `<2027` sinh `so_ho_so` ở `TimerLoad` trên client rồi check trùng trước khi `INSERT` (2 người bấm sát nhau dễ trùng `so_ho_so`).
  - `frmTiepNhan.vb:65` tính `lastSTT = GridView3.RowCount` (trùng STT nếu từng xóa SP ở giữa). `frmCopySp.vb:14` chạy `SELECT MAX(stt)+1 ... WHERE id={id1}` (lọc 1 dòng nên `MAX(stt)` luôn bằng `stt` dòng gốc → copy nhiều ký hiệu tạo ra nhiều dòng trùng `stt` và vi phạm `ONLY_FULL_GROUP_BY`!).
  - `frmDn1.vb:15` & `frmTenSpMoi.vb:11` lấy ID vừa tạo bằng `SELECT id ... ORDER BY id DESC LIMIT 1` → 2 người thêm cùng lúc sẽ nhận nhầm ID của nhau!
- **Đề xuất sửa trên Web App:** Dùng `cnhq_counters` (`FOR UPDATE`) cho mọi năm (đồng bộ với `tb_bo_dem_so` khi chạy song song); cấp `stt` bằng `SELECT COALESCE(MAX(stt),0) FROM cnhq_products WHERE dossier_id = ? FOR UPDATE`; lấy ID mới bằng `$pdo->lastInsertId()`.
- `[ ] Duyệt sửa trên Web App`

### `AUD-RACE-04` [CRITICAL] Race Condition khi gán Serial phôi GCN (`tblserialgcn`) & Cấp mã CODE doanh nghiệp (`FrmCode`)
- **Vị trí:** `frmSerialGcn.vb:39, 54`; `FrmCode.vb:13-14, 65-95`.
- **Chi tiết:**
  - `frmSerialGcn.vb:54`: `UPDATE tblserialgcn SET da_su_dung=1 WHERE so_serial_phoi_gcn='...'` **không kiểm tra `AND da_su_dung = 0`** và không dùng transaction → 2 người mở form cùng lúc có thể gán 1 phôi giấy duy nhất cho 2 GCN khác nhau. Ngoài ra nút `btDel1` xóa sạch toàn bộ phôi chưa sử dụng chỉ với 1 click!
  - `FrmCode.vb:13-14, 94`: Đọc `MAX(RIGHT(maquanly,5))` ở `Load`, cập nhật sau khi user bấm nút theo `WHERE don_vi_de_nghi_cnhq_vn = '{tendn}'` (không khóa bảng, lại lọc theo tên DN thay vì `id`!).
- **Đề xuất sửa trên Web App:**
  - Gán phôi trong Transaction với `UPDATE tblserialgcn SET da_su_dung = 1 WHERE id = ? AND da_su_dung = 0` và kiểm tra `rowCount() === 1`, kèm `UNIQUE(so_serial_phoi_gcn)` trên `cnhq_certificates`. Bỏ nút xóa hàng loạt toàn bộ kho phôi (chỉ cho xóa theo lô chọn hoặc đánh dấu hủy phôi hỏng).
  - Cấp CODE doanh nghiệp trong Transaction khóa `cnhq_counters` (`MA_QUAN_LY:VN` / `MA_QUAN_LY:INT`) và `UPDATE tbldn1 ... WHERE id = ?`.
- `[ ] Duyệt sửa trên Web App`

### `AUD-RACE-05` [HIGH] Race Condition bảng tạm dùng chung `Tam` & biến Email toàn cục trong `Task.Run`
- **Vị trí:** `dbMySql.vb:787-843`; `modSendMail.vb:6-13, 74-77, 106-110, 122-141`.
- **Chi tiết:**
  - `ImportExcelToTempTable2` drop và tạo bảng cố định `Tam` → 2 người import cùng lúc ghi đè/xóa dữ liệu của nhau.
  - `modSendMail.vb` dùng chung biến global `Email_To`, `Email_Cc`, `bSendMail` trong khi bắn `Task.Run` bất đồng bộ → 2 email gửi gần nhau ghi đè người nhận của nhau hoặc tắt cờ `bSendMail`. `SendMailCanhBaoLoginThietBiMoi` còn quên reset `Email_Cc` nên vô tình gửi CC cho địa chỉ cũ!
- **Đề xuất sửa trên Web App:** Import Excel xử lý trên RAM/temp file theo phiên request + transaction, không tạo bảng SQL tạm dùng chung. Gửi email qua đối tượng stateless (hoặc bảng hàng đợi `cnhq_email_queue` gửi theo cron/async, không dùng biến toàn cục).
- `[ ] Duyệt sửa trên Web App`

---

## Phần 3: Sai sót Tính toán Phí, Hóa đơn & Báo cáo Doanh thu

### `AUD-CALC-01` [CRITICAL] Lỗi Cartesian Join nhân gấp N lần doanh thu & VAT trên Báo cáo Kế toán
- **Vị trí:** `frmReport.vb:8-10, 34-44, 78-88`.
- **Chi tiết:**
  - `frmReport.vb:8-10`: `tblbaophi JOIN tblcnhq ON a.sohoso = b.so_ho_so` — nếu 1 hồ sơ có 10 sản phẩm (`tblcnhq` có 10 dòng), `SUM(a.thanhtien)` bị **nhân lên gấp 10 lần**!
  - `frmReport.vb:34-44` (`XuatDuLieuHoaDon`) và `L78-88` (`TheoDoiHoSo`): `tblcnhq LEFT JOIN tblbaophi ON a.so_thong_bao_nop_tien = b.sothongbaonoptien` — 1 TBP chung cho N sản phẩm cũng nhân tổng phí & VAT lên **N lần**! Đồng thời **không lọc `b.Tick = 1`** (cộng luôn khoản phí đã bỏ chọn miễn thu).
- **Đề xuất sửa trên Web App:** Nhờ tách chuẩn bảng `cnhq_fee_notices` (1 dòng / TBP) và `cnhq_fee_notice_items` (chỉ tính `is_active = 1`), toàn bộ báo cáo doanh thu/hóa đơn tổng hợp trực tiếp từ `cnhq_fee_notices` -> **tuyệt đối không còn hiện tượng nhân bản dòng theo số sản phẩm**.
- `[ ] Duyệt sửa trên Web App`

### `AUD-CALC-02` [HIGH] Dùng kiểu `Double`, xung đột dấu thập phân Locale `vi-VN` & lỗi `TienBangChu`
- **Vị trí:** `ModBaoPhi.vb:100-233`; `frmBaoPhi.vb:108,132-133,161`; `frmBaogia.vb:114,290-291,314`; `modNumber2Text.vb:50-140`.
- **Chi tiết:**
  - Dùng `Double` nhân `0.1` (VAT) và `1.1` (Tổng cộng) không làm tròn chuẩn → dễ sinh sai số dấu phẩy động (`.0000000005`).
  - `ApplyVietnamCulture()` đổi dấu thập phân thành `,` khiến `VALUES({soluong2}, {tong3})` trong `ModBaoPhi.vb` bị vỡ cú pháp SQL ngay khi số lượng có phần lẻ (VD `1,5`).
  - `modNumber2Text.TienBangChu((tong1 * 1.1).ToString)` không xử lý số thập phân, số âm hay ký hiệu `E+` → gây crash `FormatException` hoặc đọc sai số tiền bằng chữ trên văn bản pháp lý.
  - Format `{tong1:0,000}` hiển thị `0` thành `0,000`, `500` thành `0,500`.
  - `frmHoaDon.vb:85,90` hiển thị cột "Tổng phí" là tổng **chưa gồm VAT 10%**.
- **Đề xuất sửa trên Web App:** Dùng `DECIMAL(15,2)` trong MySQL và `bcmath` / số nguyên VND (`ROUND(..., 0, PHP_ROUND_HALF_UP)`) trong PHP; viết hàm đọc tiền bằng chữ thuần tiếng Việt có unit test đầy đủ (0đ, số lẻ, hàng trăm tỷ, số âm); hiển thị rõ 3 cột: *Trước VAT*, *VAT 10%*, *Tổng thanh toán*.
- `[ ] Duyệt sửa trên Web App`

### `AUD-CALC-03` [HIGH] Lệch công thức tính phí giữa Báo giá (`frmBaogia`), Báo phí mới (`ModBaoPhi`) và TBP cũ (`frmTbp`)
- **Vị trí:** `ModBaoPhi.vb:54-57, 74, 122, 145, 221-230`; `frmBaogia.vb:59-69, 75-78, 201-232`; `frmTbp.vb:76-86, 577, 601`; `frmChuyenTDNB.vb:156`.
- **Chi tiết:**
  1. Từ mốc `30/07/2026`, `ModBaoPhi.vb:221-230` hardcode đơn giá `2,100,000đ` cho `SXTN` + `"Phí đánh giá mẫu sản phẩm"`, nhưng `frmBaogia.vb` và `frmTbp.vb` không áp dụng → **Báo giá và Thông báo phí chính thức bị lệch tiền nhau**!
  2. Tài khoản ngân hàng: `frmBaoPhi.vb:80-89` đã gom 3 miền về MSB Hà Nội, nhưng `frmBaogia.vb:59-69` & `frmTbp.vb:76-86` vẫn in tài khoản cũ (ACB HCM / VIB Đà Nẵng)!
  3. `"Phí xem xét phương thức"` cho PT7: `ModBaoPhi.vb:122` đếm theo `so_luong_sp_cua_lo_hang_pt7`, còn `frmTbp.vb:601` đếm theo `so_dang_ky_ktcl_pt7` distinct.
  4. `frmChuyenTDNB.vb:156` truyền chuỗi `"NULL"` vào `ModBaoPhi.TinhPhi(..., ngay_tbp)` rồi bọc nháy đơn `'{ngay_tbp}'` → lỗi SQL chèn chuỗi `'NULL'` vào cột `DATE`.
  5. `ModBaoPhi.vb:74` chạy `DELETE FROM tblbaophi` ngoài Transaction trước khi `INSERT` từng dòng → lỗi giữa chừng là mất trắng bảng phí.
  6. `stt` dòng con `{j+1}.{q+1}`: khi `q+1 = 10` thành `2.10` dễ hiểu nhầm với `2.1` nếu ép số.
  7. Các cột đợt thanh toán `sl1, dot1, sl2, dot2` và `tblpt5` tồn tại trong DB nhưng không có logic tính toán.
- **Đề xuất sửa trên Web App:** Gom **1 Service tính phí duy nhất (`FeeCalculatorService`)** dùng chung cho cả Báo giá & Thông báo phí; cấu hình hóa biểu phí theo ngày hiệu lực (`effective_from`, không hardcode mốc `30/07/2026` hay `2,100,000` trong code) và cấu hình tài khoản ngân hàng trong `cnhq_settings`; thực thi toàn bộ tính phí trong 1 PDO Transaction. *(Cần anh/chị xác nhận quy tắc tính "Phí xem xét phương thức" PT7 theo số lô hay số ĐK KTCL, và có dùng tính năng chia Đợt 1/Đợt 2 hay bảng `tblpt5` không.)*
- `[ ] Duyệt sửa trên Web App`

### `AUD-CALC-04` [HIGH] Lỗi nghiêm trọng trong `frmHoaDon.vb` (`Me.Close()` trong vòng lặp) & Báo cáo thiếu lọc
- **Vị trí:** `frmHoaDon.vb:42-63`; `frmReport.vb:124-130`; `FrmReportHsChuaCapGcn.vb:32-46`.
- **Chi tiết:**
  - `frmHoaDon.vb:42-63`: Lệnh `Me.Close()` đặt **bên trong vòng lặp `For`**! Nếu kế toán nhập hóa đơn cho 5 hồ sơ cùng lúc rồi bấm xác nhận, app chỉ cập nhật **duy nhất hồ sơ đầu tiên** rồi đóng form! Nguy hiểm hơn: vòng lặp quét mọi dòng trên lưới có số/ngày hóa đơn (kể cả dòng đã `'Hoàn thành'` nếu bỏ filter) rồi ghi đè ngược `trang_thai = 'Đã nộp phí'`.
  - `frmReport.vb:124-130`: Thống kê hồ sơ chậm cấp GCN (>7 ngày) **bỏ sót PT3** (tổng PT1+PT5+PT7 không khớp dòng `Tổng số`) và không loại hồ sơ Hủy / Không cấp GCN.
  - `FrmReportHsChuaCapGcn.vb:32-46`: Không hề có điều kiện `WHERE ngay_cap_gcn IS NULL` → xuất toàn bộ bảng `tblcnhq` dù tên báo cáo là "Hồ sơ chưa cấp GCN"!
- **Đề xuất sửa trên Web App:** Cho phép xác nhận thanh toán theo từng TBP hoặc hàng loạt trong 1 transaction, bắt buộc kiểm tra trạng thái hiện tại `IN ('Chờ nộp phí', 'Cấp GCN, cấp TBP', ...)` (cấm ghi đè ngược hồ sơ `'Đã trả GCN'`/`'Hoàn thành'`). Sửa chính xác bộ lọc báo cáo (bổ sung PT3, lọc đúng `ngay_cap_gcn IS NULL` và loại trạng thái kết thúc/hủy).
- `[ ] Duyệt sửa trên Web App`

---

## Phần 4: Lỗi Quy trình (Workflow), Trạng thái & Đồng bộ Dữ liệu

### `AUD-WF-01` [HIGH] Ngược điều kiện `so_lan_chuyen_tdnb` & lỗi gom nhóm `idpheduyet` ở `frmChuyenTDNB.vb`
- **Vị trí:** `frmChuyenTDNB.vb:123-138, 154-170`.
- **Chi tiết:**
  - Dòng 155: `If so_lan_chuyen_tdnb <> "0" Then TinhPhi(...)` — trong khi cột `so_lan_chuyen_tdnb` mặc định `0` và **không bao giờ được tăng** → lần đầu NXL chuyển TĐNB hệ thống **không tự tính phí**!
  - Nếu chọn đồng thời nhóm SP `cap_gcn=True` và nhóm `cap_gcn=False`, vòng lặp ghi đè biến `so_tbp` liên tục → chỉ tính phí cho nhóm cuối cùng; nếu tất cả SP có `cap_gcn=False`, `id_pheduyet` truyền vào `TinhPhi` bị rỗng `""`.
  - Gửi email và gọi `Me.Close()` 2 lần **trước khi** kiểm tra `If TongSp = 0`.
- **Đề xuất sửa trên Web App:** Khi chuyển TĐNB, tự động tăng `so_lan_chuyen_tdnb += 1`, kiểm tra `count(selected_products) > 0` trước tiên, tách rõ từng batch (`cap_gcn=1` và `cap_gcn=0`) và gọi `FeeCalculatorService` độc lập cho mỗi batch có `cap_tbp = 1` trong cùng Transaction.
- `[ ] Duyệt sửa trên Web App`

### `AUD-WF-02` [HIGH] Mất 100% lịch sử ý kiến chuyển PDNB (`frmChuyenPDNB.vb`) & Lỗi bỏ qua bước thẩm định (`frmTiepNhanEdit1.vb`)
- **Vị trí:** `frmChuyenPDNB.vb:72-74`; `frmTiepNhanEdit1.vb:114-119, 724-779`.
- **Chi tiết:**
  - `frmChuyenPDNB.vb:72-74`: Chạy `UPDATE tblcnhq SET trang_thai='Chờ phê duyệt nội bộ' WHERE ... AND trang_thai='{trang_thai_hs}'` **trước**, rồi chạy `INSERT INTO tblykienxl SELECT ... FROM tblcnhq WHERE ... AND trang_thai='{trang_thai_hs}'` → câu `SELECT` luôn trả về **0 dòng**, không bao giờ ghi được lịch sử chuyển PDNB!
  - `frmTiepNhanEdit1.vb:779`: Cho phép bấm chuyển PDNB ở cả trạng thái `'Thẩm định chưa nhất trí'`, và chỉ check `nguoithamdinh = lblLastEdit.Text`. Vì ngay sau khi NTĐ trả về `'Thẩm định chưa nhất trí'`, `last_edit` đang là tên của NTĐ → NXL không cần sửa gì vẫn bấm chuyển thẳng sang `'Chờ phê duyệt nội bộ'` (vượt mặt NTĐ)!
  - `CheckDaDuyet()` (`frmTiepNhanEdit1.vb:724-766`) chỉ kiểm tra trạng thái duyệt danh mục (DN, SP, ISO) cho **1 dòng sản phẩm đang focus**, bỏ sót toàn bộ các sản phẩm khác trong hồ sơ.
- **Đề xuất sửa trên Web App:**
  - Chặt chẽ State Machine trên Backend: chỉ cho phép chuyển sang `'Chờ phê duyệt nội bộ'` khi **tất cả** sản phẩm trong đợt đang ở trạng thái `'Thẩm định nhất trí'` và chưa bị sửa sau thời điểm NTĐ duyệt (so sánh `product.updated_at <= last_review_approved_at`).
  - Kiểm tra danh mục đã duyệt (`tbldn1`, `tbltensp`, `tblchungchi`) trên **toàn bộ sản phẩm** thuộc đợt trước khi chuyển bước.
  - Ghi `cnhq_status_history` & `tblykienxl` theo danh sách `product_ids` tường minh trong cùng transaction.
- `[ ] Duyệt sửa trên Web App`

### `AUD-WF-03` [HIGH] Lỗi `frmPheDuyet.vb`: cấp nhầm TBP, không tăng `so_lan_thu_hoi_pd`, bỏ qua lỗi `Luu()`, nhân bản sai `tblbaophi`
- **Vị trí:** `frmPheDuyet.vb:120-165, 205-208, 229-236`; `frmTiepNhanEdit1.vb:770, 1110, 1200`.
- **Chi tiết:**
  1. `If cap_tbp = True OrElse ngay_cap_tbp = ""` (`L156`): Khi `cap_gcn = False` và `cap_tbp = False`, do SP mới có `ngay_cap_tbp = ""` nên điều kiện vẫn `True` → **cấp nhầm Số TBP** và gán `'Không cấp GCN, cấp TBP'`; trạng thái `'Tạm dừng xử lý'` hầu như không bao giờ đạt được.
  2. `so_lan_thu_hoi_pd` được đọc ở nhiều nơi để giữ nguyên số GCN/TBP cũ khi thu hồi và duyệt lại, nhưng **không có bất kỳ lệnh nào tăng cột này**!
  3. `Luu()` đặt `Return False` trước `MsgBox(...)` (dòng 206-207) và `btPheDuyet_Click` (dòng 229) **không kiểm tra kết quả `Luu()`** → dù lưu GCN lỗi vẫn chạy tiếp `INSERT tblbaophi` + `tblykienxl` và báo thành công!
  4. Dòng 230-232 luôn `INSERT INTO tblbaophi` số TBP mới mà không xóa/đánh dấu hủy bản ghi `/DT` cũ và không kiểm tra `cap_tbp = 1`.
- **Đề xuất sửa trên Web App:**
  - Tách điều kiện rõ ràng: chỉ cấp số TBP mới khi `cap_tbp = 1` và chưa có số chính thức (`is_draft = 1` hoặc `NULL`).
  - Khi thu hồi phê duyệt (bổ sung chức năng chính thức có lý do + quyền `quyenpd`/`quyentdtt`), tự động tăng `so_lan_thu_hoi_pd += 1` và ghi `cnhq_status_history`.
  - Cập nhật `cnhq_fee_notices.so_thong_bao_nop_tien` từ `/DT` sang `/BP-xx` (`is_draft = 0`) tại chỗ thay vì nhân bản dòng mồ côi. Toàn bộ phê duyệt nằm trong 1 PDO Transaction (rollback sạch nếu có lỗi).
- `[ ] Duyệt sửa trên Web App`

### `AUD-WF-04` [HIGH] Lỗi cập nhật diện rộng nguy hiểm khi key rỗng & lệch phạm vi lọc (`frmTiepNhanEdit1`, `frmChuyenTDTT`, `frmGiaHanXL`, `frmLuanChuyenHs`)
- **Vị trí:** `frmTiepNhanEdit1.vb:913, 1110, 1200`; `frmChuyenTDTT.vb:19, 46, 53, 57`; `frmGiaHanXL.vb:19-21, 30, 49, 67`; `frmLuanChuyenHs.vb:31-50`; `frmYKien2.vb:203`.
- **Chi tiết:**
  - `frmTiepNhanEdit1.vb:913`: `UPDATE tblcnhq SET trang_thai='Chờ nộp phí' WHERE so_thong_bao_nop_tien='{lblSoTbp.Text}'` — nếu `lblSoTbp` rỗng (SP thuộc `'Cấp GCN, không cấp TBP'`) sẽ có nguy cơ **đổi trạng thái hàng loạt hồ sơ trên toàn DB**!
  - `frmChuyenTDTT.vb:19 vs 46,57`: Hiển thị lưới lọc theo `trang_thai`, nhưng khi Duyệt/Từ chối lại `UPDATE` theo `idpheduyet` (lệch phạm vi). Ngoài ra `txtLyDo` có text mẫu sẵn nên bấm Từ chối không cần nhập lý do vẫn vượt qua `If txtLyDo.Text = ""`.
  - `frmGiaHanXL.vb:19-21, 67`: Khi từ chối gia hạn **không xóa `deadline_new = NULL`** (nên nhãn `'Gia hạn xử lý'` hiển thị mãi mãi); luôn ép toàn bộ `so_ho_so` về `'Đang xử lý'` bất kể trạng thái hiện tại.
  - `frmLuanChuyenHs.vb:39, 50`: `UPDATE tblluanchuyen ... WHERE so_ho_so='{sohoso}'` ghi đè toàn bộ lịch sử các lần luân chuyển trước; khi đổi đơn vị không xóa NXL/NTĐ cũ.
  - `frmYKien2.vb:203`: Chuyển sang `'Dừng xử lý'` nhưng không có màn hình/nút nào để khôi phục hồ sơ bị dừng.
- **Đề xuất sửa trên Web App:** Mọi hành động chuyển trạng thái đều truyền danh sách `batch_id` / `product_ids` + `expected_current_status` (Optimistic Locking), từ chối nếu key rỗng; khi từ chối gia hạn reset `deadline_new = NULL`; cập nhật `tblluanchuyen` theo `id` bản ghi yêu cầu mới nhất; bổ sung luồng khôi phục hồ sơ `'Dừng xử lý'` có phân quyền lãnh đạo.
- `[ ] Duyệt sửa trên Web App`

### `AUD-WF-05` [HIGH] Lỗi ngược thứ tự lưu ở `frmLaymau.vb` & lỗi tách ký hiệu ở `frmChuyen.vb`
- **Vị trí:** `frmLaymau.vb:208-218, 285, 292, 367-382`; `frmChuyen.vb:47-48, 78-81, 97, 125`.
- **Chi tiết:**
  - `frmLaymau.vb:367-382`: Chạy `UPDATE tblcnhq a JOIN tbllaymau2 b ... SET serial_mau_san_pham_do_kiem = b.serial` **TRƯỚC** khi gọi `adapter1.Update(dt1)` → serial niêm phong vừa nhập chưa được lưu vào `tbllaymau2` nên **không đồng bộ sang `tblcnhq`**! Dữ liệu cũ trong `db_phongchungnhan.sql:495-520` có `stt_ky_hieu = NULL` cũng khiến `JOIN ON a.stt = b.stt_ky_hieu` trượt. Nếu `so_luong_sp_cua_lo_hang_pt7` rỗng hoặc lớn hơn mức max của `tbllaymau` sẽ crash `CInt("")`.
  - `frmChuyen.vb:78-81`: Tách `"1. Model A"` bằng `Split(kyhieu, ". ").Length = 2` → nếu tên ký hiệu có chứa `". "` sẽ UPDATE trượt 0 dòng mà vẫn báo thành công! Nút `btTD1`/`btTD2` khóa nhầm `btToTd` (cho phép double-click ghi trùng), và `SendEmail` luôn gửi `To = NTĐ, Cc = NXL` kể cả khi NTĐ trả bài lại cho NXL.
- **Đề xuất sửa trên Web App:** Lưu `tbllaymau2` bằng `product_id` (FK) trong Transaction rồi mới đồng bộ sang `cnhq_product_test_reports`; kiểm tra định mức lấy mẫu biên trên (lấy bậc cao nhất nếu lô vượt ngưỡng). Chuyển thẩm định luôn dùng `product_id`, không bao giờ parse chuỗi `"{stt}. {ky_hieu}"`, và định tuyến email đúng chiều người gửi → người nhận.
- `[ ] Duyệt sửa trên Web App`

---

## Phần 5: Lỗi Dữ liệu, Validate & Xử lý Ngày tháng

### `AUD-DATA-01` [HIGH] Copy-paste ghi đè MST Doanh nghiệp đề nghị bằng MST Đơn vị báo phí (`frmAddDoanhNghiep.vb`)
- **Vị trí:** `frmAddDoanhNghiep.vb:9, 143`; `frmDn.vb:128-138`.
- **Chi tiết:**
  - `frmAddDoanhNghiep.vb:9`: `ma_so_dn='{txtKh2Maso.Text}'` — gán nhầm MST của Đơn vị báo phí (`txtKh2Maso`) vào cả `ma_so_dn` của Đơn vị đề nghị CNHQ (đáng lẽ phải là `txtKh1Maso.Text`)!
  - `frmDn.vb:128-138`: Nút "Thêm DN1" (`btAdd1_Click`) trong màn hình Danh mục Doanh nghiệp lại mở `frmAddDoanhNghiep` (là form chuyên dùng để `UPDATE tblcnhq WHERE so_ho_so='{sohoso}'`), thay vì mở `frmDn1`!
- **Đề xuất sửa trên Web App:** Tách rõ ràng Form thêm/sửa Danh mục Doanh nghiệp (`tbldn1/2/3`) và Popup chọn lại DN cho Hồ sơ (`cnhq_dossiers`), map chính xác `ma_so_dn = dn1.ma_so_dn` và `ma_so_dn_bao_phi = dn2.ma_so_dn_bao_phi`.
- `[ ] Duyệt sửa trên Web App`

### `AUD-DATA-02` [HIGH] Mất dữ liệu Hóa đơn lô hàng PT7 & Crash khi mở `frmAddTkhq.vb`; Lệch mảng `#*` ở `frmAddKqdk.vb` & `frmAddChungChi.vb`
- **Vị trí:** `frmAddTkhq.vb:20, 28-42`; `frmAddKqdk.vb:2, 46-57, 76-83`; `frmAddChungChi.vb:40, 94-102`.
- **Chi tiết:**
  - `frmAddTkhq.vb`: Hàm `Load` quên đọc 2 cột `so_hoa_don_pt7`, `ngay_hoa_don_pt7`, nhưng `btSave` vẫn `UPDATE` đè bằng chuỗi rỗng/`NULL` → mở form lên bấm Lưu là **xóa mất trắng thông tin hóa đơn PT7**! Đồng thời `Convert.ToDateTime(DBNull)` và `Split("", "#*")` gây crash ngay khi mở hồ sơ chưa có ngày TKHQ.
  - `frmAddKqdk.vb` & `frmAddChungChi.vb`: Khi hồ sơ đã có sẵn nhiều bản ghi `#*`, chọn mới không bấm `+` sẽ ghi đè 3 ô text nhưng giữ nguyên 3 ô `#*` cũ → **lệch số phần tử mảng**! Nút `btClear` cũng quên reset `MotNmsx = 1` → thêm lại tạo tiền tố rỗng `#*...`.
- **Đề xuất sửa trên Web App:** Chuẩn hóa thành các bảng con 1-N (`cnhq_product_pt7_docs`, `cnhq_product_test_reports`, `cnhq_product_factories`) với UI bảng con động (Thêm dòng / Sửa dòng / Xóa dòng) → chấm dứt vĩnh viễn lỗi lệch mảng `#*` và mất trường khi load.
- `[ ] Duyệt sửa trên Web App`

### `AUD-DATA-03` [HIGH] Lỗi tính Deadline mâu thuẫn & Ngày hết hạn GCN thiếu PT5 / lệch 1 ngày PT1
- **Vị trí:** `modDeadLine.vb:34-50`; `frmGiaoXuLy.vb:93, 103, 171-184`; `frmPheDuyet.vb:132-138`; `frmExportGcn.vb:191-197`.
- **Chi tiết:**
  1. **Deadline:** `frmGiaoXuLy.vb:93` dùng `DeadLineCal` (đọc `tblletet`, PT1=7, PT3=5, PT5/7=15 ngày làm việc). Nhưng khi đổi ngày giao (`L171-184`), code lại **hardcode 3 ngày lễ năm 2026** (bỏ qua `tblletet`, Tết Âm lịch, Giỗ tổ) và **quên mất `Case "3"`** (khiến PT3 ra `songay = 0`, deadline trùng ngày giao!). Ngoài ra chỉ chặn `deadline = ngaygiao`, không chặn `deadline < ngaygiao`. `modDeadLine.vb:34` lọc `YEAR(ngayletet) >= YEAR(NOW())` làm sai nếu tính lại cho hồ sơ năm trước.
  2. **Ngày hết hạn GCN:** `frmPheDuyet.vb:132-138` tính PT1 = `ngay_cap.AddYears(3)` (tròn 3 năm, **không `-1 ngày`**), PT3 = `AddYears(5).AddDays(-1)` (trừ 1 ngày), **PT5 bị bỏ quên không tính ngày hết hạn**, PT7 để `NULL` (nhưng `frmExportGcn.vb:191-197` lại tự fallback ngày rỗng thành `AddYears(5).AddDays(-1)`!).
- **Đề xuất sửa trên Web App:**
  - Dùng duy nhất `DeadlineService` đọc bảng `tblletet` (theo khoảng năm thực tế của `ngay_giao`) + bảng cấu hình số ngày theo PT (số hóa thay cho `tbltimeline` đang bỏ trống); validate `deadline > ngay_giao`.
  - Thống nhất công thức ngày hết hạn GCN ở `CertificateService` (cần anh/chị xác nhận chốt: PT1 = `+3 năm - 1 ngày` hay `+3 năm`, PT3 = `+5 năm - 1 ngày`, PT5 = `+3 năm - 1 ngày`?, PT7 = `NULL` theo lô và tuyệt đối không tự bịa fallback khi xuất Word!).
- `[ ] Duyệt sửa trên Web App`

### `AUD-DATA-04` [MEDIUM] Nhiều lỗi nhỏ nhưng ảnh hưởng trực tiếp dữ liệu hàng ngày
1. **Không đồng bộ thông tin chung khi sửa trên lưới (`frmTiepNhanEdit1.vb:198-215`):** Sửa tên/địa chỉ DN trên 1 dòng sản phẩm không tự cập nhật các sản phẩm khác cùng `so_ho_so` → *Sửa:* tách màn hình Thông tin chung Hồ sơ (`cnhq_dossiers`) và Danh sách Sản phẩm (`cnhq_products`).
2. **Bind sai cột khi mở hồ sơ cũ thêm SP (`frmTiepNhan.vb:473-534`):** Dòng 494 bind nhầm `loaihinh_cnhq` (`'A'`) vào `cbLoaiHinhDnCnhq` và quên SELECT `tra_kq_tai`, `hinh_thuc_tra`, `ma_nguon_goc_tl` → *Sửa:* thêm SP mới chỉ insert vào `cnhq_products` liên kết `dossier_id`, tự thừa kế toàn bộ thông tin cấp hồ sơ.
3. **Validate Mã HS luôn báo sai (`frmTiepNhanEdit1.vb:863-868`):** `IsNumeric("8517.62.59")` trả `False` do có 2 dấu chấm → *Sửa:* validate bằng Regex chuẩn `^\d{4}\.\d{2}\.\d{2}$`.
4. **Nút `BtTL` xóa trắng mã TL của PT1 (`frmTiepNhanEdit1.vb:1020-1055`) & `tinhTL()` (`frmTiepNhan.vb:748-780`) sai PT3:** `BtTL` bỏ quên `WHEN '1'` làm PT1 thành `NULL`; `frmTiepNhan` tính PT3 thành `"C"` thay vì `"A"` và thiếu ký tự `L` → *Sửa:* hợp nhất vào 1 hàm duy nhất `CertificateCodeService::calculateTL($pt, $nguonGoc, $isDnSameHsx, $hasFactory)`.
5. **Nút `btSync` lỗi SQL 100% (`frmTiepNhanEdit1.vb:1142-1197`):** Chạy chuỗi rỗng `"UPDATE tblcnhq SET "` → *Sửa:* thay bằng tính năng Import/Update Excel chuẩn có preview diff & validation.
6. **`frmCombo.vb:3-8` không khôi phục `cap_tbp = 1`:** Chuyển từ `"Combo toàn phần"` về `"Không Combo"` vẫn bị kẹt `cap_tbp = 0` → *Sửa:* tự động đồng bộ `cap_tbp = ($hinhthuc === 'Combo toàn phần' ? 0 : 1)` cho các SP chưa cấp TBP chính thức.
7. **`frmTiepNhan.vb:106` ghi đè bảng danh mục gốc `tbltensp`:** Mỗi lần tiếp nhận lại `UPDATE tbltensp SET qcvn = ...` làm biến đổi dữ liệu chuẩn của danh mục → *Sửa:* chỉ lưu QCVN vào `cnhq_product_qcvns` của hồ sơ, không sửa ngược danh mục gốc khi tiếp nhận.
8. **`frmTraCuuHs.vb:120-123 & 81`:** `FIND_IN_SET` bỏ sót mọi QCVN từ vị trí thứ 2 do dấu cách sau dấu phẩy `, `; `dv.RowFilter = GV.ActiveFilterString` crash khi xuất Excel đang lọc → *Sửa:* tra cứu QCVN qua `JOIN cnhq_product_qcvns` và xuất Excel từ đúng query API đang lọc trên Backend.
9. **`frmYKien1.vb:120`:** Nhánh sửa ý kiến dùng `id` của `tblcnhq` thay vì `tblykienxl.id` → *Sửa:* sửa/xóa ý kiến luôn theo `tblykienxl.id` và kiểm tra tác giả/quyền.
10. **Lỗi View kiểm tra lủng số (`db_phongchungnhan.sql:5945, 5954`):** `vw_canh_bao_lung_so_tbp` dùng `WHERE ... > 11` (lỗi gõ dư số 1, phải là `> 1`, bỏ sót toàn bộ trường hợp lủng từ 1–10 số!); `vw_canh_bao_lung_so_gcn` có dấu `)` thừa trong dump → *Sửa:* xây API kiểm tra lủng số chuẩn xác trên Web với điều kiện `> 1`.
- `[ ] Duyệt sửa tất cả 10 mục trong AUD-DATA-04 trên Web App`

---

## Phần 6: Lỗi Xuất Văn bản (Word / PDF / Excel / QR) & Code thừa

### `AUD-DOC-01` [HIGH] Lỗi xuất Giấy chứng nhận (`frmExportGcn.vb`) & Phiếu tiếp nhận (`frmTiepNhan_Phieu.vb`)
- **Vị trí:** `frmExportGcn.vb:54, 61, 181, 353, 521, 595, 799, 835-840, 954, 960, 998-1000, 1052`; `frmTiepNhan_Phieu.vb:20-25, 120, 156, 217`; `modGemboxDoc.vb:8-9, 23, 90`.
- **Chi tiết:**
  1. `frmExportGcn.vb`: Dùng biến global `phuongthuc` thay vì `pt` cục bộ của từng dòng GCN; PT5 **chắc chắn crash** `ArgumentOutOfRangeException` tại `isos(0)` trong `ExportGcnAsync`; khi xuất GCN có side-effect âm thầm chạy `UPDATE tblcnhq SET nha_may_san_xuat = NULL ...`; dịch sai tiếng Anh pháp lý **"lô hàng" → `"lottery"`**, sai chính tả `"mornitoring"`, `"In word"`.
  2. `frmTiepNhan_Phieu.vb`: Tick sai hoàn toàn checkbox `hsgom` (dùng index mảng `hsgoms` thay vì index item trong listbox); so sánh phân biệt hoa/thường `"Trả trực tiếp"` vs `"Trả Trực tiếp"` khiến `#tt` **không bao giờ được tick**; in `#nguoitn` bằng tên người bấm in (`hoten`) thay vì `nguoi_tiep_nhan` thực tế.
  3. `modGemboxDoc.vb:23`: `ApplyItalicBetweenMarkers` lỗi bỏ sót thẻ `*en*`/`*en#` nếu Word tách Run.
  4. `frmDoanDg.vb:22,24,106-108,129-133`: Lệch index email lái xe (`ORDER BY hoten` vs `ORDER BY email`); quên `bSendMail = True` nên email thông báo đoàn đánh giá **không bao giờ được gửi**.
  5. `frmGhepCutPdf.vb:182`: Nguy cơ **Path Traversal** khi tách PDF lấy tên file từ metadata `Keywords`.
- **Đề xuất sửa trên Web App:**
  - Sinh tài liệu `.docx`/`.pdf` trên server PHP bằng template chuẩn (hoặc thư viện pure-PHP không cần Composer CLI như PHPWord bản đóng gói / HTML-to-PDF trình duyệt hoặc Dompdf/mPDF đóng gói sẵn), sửa toàn bộ bản dịch tiếng Anh (`"lot"`, `"monitoring"`, `"In words"`), tách sạch side-effect khỏi thao tác xuất file, fix chính xác checkbox `hsgom` và `nguoi_tiep_nhan`.
  - Sanitize `basename()` cho mọi thao tác file PDF.
- `[ ] Duyệt sửa trên Web App`

### `AUD-DEAD-01` [LOW] Danh sách File / Form / Bảng / Hàm chết (Không cần chuyển đổi sang Web)
Các thành phần sau đã xác nhận là **rác / không được compile / không có nơi gọi** — đề xuất **KHÔNG chuyển đổi** sang Web App để hệ thống tinh gọn:
- **Form không compile trong `.vbproj`:** `frmTiepNhan - Copy.vb`, `frmTiepNhanEdit.vb`, `frmTiepNhanEdit2.vb`, `frmHesonhom.vb`, `ucCard.vb`.
- **Form chết / rỗng:** `frmXuLyHs.vb`, `frmEmail.vb`, `frmBaoPhi_Add.vb` (rỗng), `frmViewDocx.vb`, `frmExport.vb` (chạy SQL tự do — bỏ vì bảo mật).
- **Module chết / Desktop-only:** `modSql.vb`, `modSqlScripts.vb`, `modApiHelper.vb`, `modExample.vb`, `modQRCode.vb`, `modDrawLogo.vb`, `ApiHelper.vb`, `modeCheckUpdate.vb`, `modDateFormat.vb`, `ModGetPublicIP.vb`, `MaterialButton.vb`, `frmMain.vb:716` (`Select Case "A"'TTHS.ToString` — toàn bộ khối tô màu trạng thái bị comment nhầm).
- **Bảng DB không sử dụng:** `tblkh`, `tblnmsx`, `tblpt5` *(xác nhận lại với nghiệp vụ)*, `tbltest`, `tbltimeline` *(chuyển khái niệm thành bảng cấu hình deadline)*, `tblmau` & `version_tn` *(chỉ phục vụ desktop VB.NET)*.
- `[ ] Duyệt loại bỏ các thành phần chết khỏi phạm vi Web App`
