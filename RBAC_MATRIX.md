# Phân tích Hệ thống Phân quyền & Ma trận RBAC (`RBAC_MATRIX.md`)

> **Phạm vi:** Tổng hợp 100% logic kiểm tra phân quyền đang tồn tại trong dự án VB.NET (`tblcanbo`, `tblcauhinh`, `frmMain`, `frmLogin`, `frmTiepNhanEdit1`, `frmPheDuyet`, `frmCanbo`, `frmPhanQuyenGv`, các form danh mục và nghiệp vụ) và thiết kế kiến trúc phân quyền chuẩn RBAC + Scope + Workflow Guard cho Web App (PHP 8.1 PDO Backend + Vue 3 Frontend).

---

## 1. Phân tích hiện trạng Phân quyền trong VB.NET

### 1.1. 21 yếu tố kiểm soát quyền hiện có trong `tblcanbo` & hệ thống cũ

| Nguồn | Cột / Thuộc tính | Ý nghĩa trong VB.NET | Trạng thái thực tế & Lỗ hổng phát hiện |
|---|---|---|---|
| `tblcanbo` | `level` (`0` = Admin, `5` = Thường) | Quản trị nhân sự (`mnuCanbo`, `mnuChangeAdmin`), reset mật khẩu, lọc báo giá | Biến global khởi tạo `= 0`; một số menu hệ thống không dùng `level = 0` mà hardcode tên cá nhân |
| Hardcode | `hoten = "Vũ Trọng Thinh"` | Mở menu upload mẫu/update/SQL2Excel, bypass khóa cột & nút xóa | **Cần xóa bỏ**, thay bằng vai trò `SUPER_ADMIN` |
| `tblcanbo` | `ma_i` (`A`/`B`/`C`) & `abc` (`'A','B'`) | Phạm vi dữ liệu theo miền/chi nhánh | Đang lọc chuỗi trực tiếp; bị lỗi ghi đè biến global `ma_i` tại `frmCanbo.vb:143` |
| `tblcanbo` | `trangthai` (`Enable`/`Disable`) | Trạng thái kích hoạt tài khoản | **Lỗi nghiêm trọng:** `frmLogin.vb:35-39` không kiểm tra `trangthai = 'Enable'` khi đăng nhập |
| `tblcanbo` | `quyentn` | Tiếp nhận hồ sơ mới, thêm SP, xóa HS đăng ký mới, set Combo, trả GCN | Hoạt động ở `frmMain`; không check lại bên trong `frmTiepNhan`/`frmCombo` |
| `tblcanbo` | `quyengv` | Giao xử lý/thẩm định, xem hồ sơ cả miền, đề xuất luân chuyển | **Lỗ hổng lớn:** `frmPhanQuyenGv` cho phép mọi user tự bật `quyengv = 1`! |
| `quyenxl` | `tblcanbo.quyenxl` | Lọc ứng viên NXL, sửa thông tin xử lý/báo phí, đề nghị gia hạn | Bị ghi đè nhầm ở `frmTiepNhanEdit1.vb:84` (`btDn.Enabled = True`) |
| `quyentd` | `tblcanbo.quyentd` | Lọc ứng viên NTĐ khi giao việc (`frmGiaoXuLy`) | Không kiểm tra trên UI `frmChuyen` |
| `quyenpd` | `tblcanbo.quyenpd` | Lãnh đạo đơn vị duyệt chuyển TĐTT & thu hồi TĐTT | Bị lỗ hổng tự bật qua `frmPhanQuyenGv` |
| `quyentdtt` | `tblcanbo.quyentdtt` | Thẩm định tập trung toàn quốc, mở tab cấp GCN/TBP (`frmPheDuyet`) | `frmPheDuyet` không khóa nút `btPheDuyet` nếu `quyentdtt = False` |
| `quyenlc` | `tblcanbo.quyenlc` | Phê duyệt luân chuyển giữa các miền & phê duyệt gia hạn deadline | Không có UI gán trong `frmCanbo` |
| `quyenkt` | `tblcanbo.quyenkt` | Xác nhận hóa đơn / đã nộp phí (`frmHoaDon`) | `mnuReport` (Báo cáo kế toán) lại không check `quyenkt` |
| `quyendn` | `tblcanbo.quyendn` | Sửa/xóa/duyệt danh mục Doanh nghiệp (`tbldn1/2/3`) | Không có UI gán trong `frmCanbo` |
| `quyensp` | `tblcanbo.quyensp` | Sửa/xóa/duyệt danh mục Tên sản phẩm (`tbltensp`) | Bị dùng nhầm thay cho `quyenqc` ở `frmQcvn1.vb:23` |
| `quyenqc` | `tblcanbo.quyenqc` | Quản lý danh mục QCVN (`tblqcvn`) | **0 tham chiếu kiểm tra quyền** (bị bỏ quên) |
| `quyeniso` | `tblcanbo.quyeniso` | Sửa/xóa/duyệt Chứng chỉ ISO (`tblchungchi`) | Không có UI gán trong `frmCanbo` |
| `quyenseri` | `tblcanbo.quyenseri` | Tạo & gán Serial phôi GCN (`tblserialgcn`) | Không có UI gán trong `frmCanbo` |
| `quyendvdk` | `tblcanbo.quyendvdk` | Quản lý Đơn vị đo kiểm (`tbldvdk`) | **0 tham chiếu kiểm tra quyền** — ai cũng sửa/xóa được |
| `quyenhsx` | `tblcanbo.quyenhsx` | Quản lý Hãng sản xuất (`tblhsx1`) | **0 tham chiếu kiểm tra quyền** — ai cũng sửa/xóa được |
| `quyencn` | `tblcanbo.quyencn` | Cấp & xóa mã CODE doanh nghiệp (`FrmCode`) | Không có UI gán trong `frmCanbo`; `frmDn.vb:305` bật lại nhầm nút `BtSendEmail` |
| `tblcauhinh` | `them_y_kien`, `sua_y_kien`, `xoa_y_kien` | Bật/tắt toàn cục thao tác ý kiến xử lý (`frmYKien1`, `frmYKien2`) | Không có màn hình quản trị trong app; `frmYKien2` không kiểm tra tác giả khi xóa |

---

## 2. Thiết kế Kiến trúc Phân quyền Chuẩn cho Web App (3 Lớp bảo vệ)

Không sửa cấu trúc bảng `tblcanbo`. Tạo bổ sung 4 bảng tiền tố `sys_` (`sys_roles`, `sys_permissions`, `sys_role_permissions`, `sys_user_roles`, cộng thêm `sys_user_permission_overrides` cho quyền đặc thù từng người) và **tự động đồng bộ khởi tạo từ 16 cờ của `tblcanbo`**.

Mọi yêu cầu nghiệp vụ đi qua **3 lớp kiểm tra bắt buộc ở PHP Backend**:
1. **Lớp 1 — Authentication & Account Status (`AuthMiddleware`):** Kiểm tra phiên đăng nhập hợp lệ + `tblcanbo.trangthai = 'Enable'`.
2. **Lớp 2 — RBAC Permission (`PermissionMiddleware`):** Kiểm tra user có mã quyền cụ thể (VD: `dossier.assign`, `batch.approve_tdtt`, `catalog.iso.approve`).
3. **Lớp 3 — Data Scope & Workflow State Policy (`PolicyGuard`):**
   - **Data Scope (Phạm vi miền/sở hữu):**
     - `ALL`: Toàn quốc 3 miền (`A`, `B`, `C`).
     - `MULTI_REGION`: Theo danh sách `tblcanbo.abc` (VD `A,B`).
     - `REGION`: Chỉ theo `tblcanbo.ma_i` của user.
     - `OWN`: Chỉ hồ sơ mà user là `nguoi_xu_ly_id`, `nguoi_tham_dinh_id`, `nguoi_tiep_nhan_id`, hoặc thành viên đoàn đánh giá (`truong_doan_id`/`thanh_vien_id`).
   - **Workflow State Guard:** Hành động chỉ hợp lệ ở đúng trạng thái hiện tại (VD: chỉ được `approve_tdtt` khi đợt ở `'Đang thẩm định tập trung'`; chỉ được `delete_dossier` khi ở `'Đăng ký mới'`).

### Định nghĩa 9 Vai trò (Roles) tiêu chuẩn

| Mã Role | Tên vai trò | Ánh xạ từ `tblcanbo` cũ | Phạm vi dữ liệu mặc định |
|---|---|---|---|
| `SUPER_ADMIN` | Quản trị hệ thống | `level = 0` (thay thế cả hardcode tên cá nhân) | `ALL` |
| `TIEP_NHAN` | Cán bộ Tiếp nhận & Trả KQ | `quyentn = 1` | `REGION` (hoặc `MULTI_REGION` nếu có `abc`) |
| `CHUYEN_VIEN_XL` | Chuyên viên Xử lý hồ sơ | `quyenxl = 1` | `OWN` (hồ sơ được giao xử lý) |
| `THAM_DINH_NB` | Cán bộ Thẩm định nội bộ | `quyentd = 1` | `OWN` (hồ sơ được giao thẩm định) |
| `LANH_DAO_DV` | Lãnh đạo đơn vị (Phân công & PDNB) | `quyengv = 1` và/hoặc `quyenpd = 1` | `REGION` / `MULTI_REGION` |
| `THAM_DINH_TT` | Cán bộ Thẩm định tập trung | `quyentdtt = 1` | `ALL` |
| `LANH_DAO_TT` | Lãnh đạo Trung tâm (Luân chuyển & Gia hạn) | `quyenlc = 1` | `ALL` |
| `KE_TOAN` | Kế toán (Hóa đơn & Báo cáo) | `quyenkt = 1` | `REGION` (hoặc `ALL` nếu Kế toán trưởng) |
| `QUAN_LY_DM` | Quản trị Danh mục, Phôi & CODE | Các cờ `quyendn`, `quyensp`, `quyenqc`, `quyeniso`, `quyenseri`, `quyendvdk`, `quyenhsx`, `quyencn` | `ALL` (chỉ tác động module danh mục được cấp) |

> **Lưu ý:** Một cán bộ thực tế có thể mang **nhiều Role cùng lúc** (VD vừa là `CHUYEN_VIEN_XL` vừa là `THAM_DINH_NB`, hoặc vừa là `LANH_DAO_DV` vừa có quyền `catalog.iso.approve`). Hệ thống hợp nhất quyền theo phép hội (`UNION` permissions) và lấy `Data Scope` rộng nhất trong các Role áp dụng cho tài nguyên đó.

---

## 3. Ma trận Phân quyền Chi tiết (Backend API & Frontend UI)

**Ký hiệu trong bảng:**
- `✅` = Có quyền toàn phạm vi theo Data Scope của Role
- `👤` = Chỉ cho hồ sơ mình phụ trách (`OWN`: NXL / NTĐ / Người tiếp nhận / Tác giả)
- `🔒` = Chỉ khi hồ sơ ở đúng trạng thái quy trình (State Guard)
- `⚙️` = Gán theo quyền chi tiết danh mục tương ứng (`quyendn`, `quyensp`, `quyenqc`, `quyeniso`, `quyenseri`, `quyendvdk`, `quyenhsx`, `quyencn`)
- `—` = Không có quyền (Backend trả `403 Forbidden`, Frontend ẩn nút/menu)

### 3.1. Nhóm Chức năng Hồ sơ & Quy trình Xử lý

| Chức năng / Hành động | Mã quyền Backend (`permission_code`) | `SUPER_ADMIN` | `TIEP_NHAN` | `CHUYEN_VIEN_XL` | `THAM_DINH_NB` | `LANH_DAO_DV` | `THAM_DINH_TT` | `LANH_DAO_TT` | `KE_TOAN` | Frontend Menu / Nút bấm & Điều kiện hiển thị |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **Xem danh sách hồ sơ** (`view`) | `dossier.view` | ✅ | ✅ | 👤 | 👤 | ✅ | ✅ | ✅ | ✅ | Menu `Hồ sơ CNHQ`; filter tự động khóa theo Data Scope |
| **Đăng ký mới hồ sơ / Thêm SP / Import Excel** (`create`) | `dossier.create` | ✅ | ✅ | — | — | — | — | — | — | Nút `Đăng ký mới`, `Thêm SP` (chỉ khi `Đăng ký mới`), `Import Excel` |
| **Xác nhận Tiếp nhận chính thức** (`Đăng ký mới` → `Chờ phân công`) | `dossier.receive` | ✅ | ✅🔒 | — | — | — | — | — | — | Nút `Tiếp nhận` (chỉ hiện khi `trang_thai = 'Đăng ký mới'`) |
| **Thiết lập Hình thức Combo** (`edit`) | `dossier.set_combo` | ✅ | ✅🔒 | — | — | ✅🔒 | — | — | — | Nút `Hình thức Combo` (chỉ khi chưa cấp TBP chính thức) |
| **Xóa hồ sơ đăng ký mới** (`delete`) | `dossier.delete` | ✅🔒 | ✅🔒 | — | — | — | — | — | — | Nút `Xóa hồ sơ` (chỉ khi `trang_thai = 'Đăng ký mới'`, không xóa HS đã phân công) |
| **In / Xuất Phiếu tiếp nhận** (`export`) | `dossier.export_receipt` | ✅ | ✅ | 👤 | 👤 | ✅ | ✅ | ✅ | — | Nút `Phiếu tiếp nhận` trên thanh công cụ & chi tiết HS |
| **Phân công NXL & NTĐ** (`assign`) | `dossier.assign` | ✅ | — | — | — | ✅🔒 | — | ✅🔒 | — | Nút `Giao xử lý` (khi `Chờ phân công`..`Thẩm định chưa nhất trí`; không ghi đè SP đã cấp GCN) |
| **Sửa chi tiết HS, SP, DN, KQĐK, ISO, TKHQ, TTBS, Copy/Xóa SP** (`edit`) | `dossier.edit_detail` | ✅ | ✅🔒* | 👤🔒 | — | — | — | — | — | Nút `Lưu`, nhóm nút cập nhật kỹ thuật (*Tiếp nhận chỉ sửa khi `Đăng ký mới`; NXL sửa khi `Đang xử lý` / trả lại) |
| **Sửa cột hệ thống nhạy cảm** (`so_gcn`, `ngay_cap_gcn`, `HS cũ`) | `dossier.edit_system_fields` | ✅ | — | — | — | — | — | — | — | Chỉ `SUPER_ADMIN` (thay hardcode `"Vũ Trọng Thinh"`), bắt buộc nhập lý do & ghi audit log |
| **Đề nghị gia hạn deadline** (`create`) | `deadline.request` | ✅ | — | 👤🔒 | — | — | — | — | — | Nút `Đề nghị gia hạn` (chỉ khi `Đang xử lý`) |
| **Phê duyệt / Từ chối gia hạn deadline** (`approve`) | `deadline.approve` | ✅ | — | — | — | — | — | ✅🔒 | — | Nút `Duyệt gia hạn` (chỉ khi `Chờ phê duyệt gia hạn xử lý`) |
| **Đề nghị luân chuyển miền** (`create`) | `transfer.request` | ✅ | — | — | — | ✅🔒 | — | — | — | Nút `Đề nghị luân chuyển` (chỉ khi `Chờ phân công`) |
| **Phê duyệt / Từ chối / Luân chuyển trực tiếp** (`approve`) | `transfer.approve` | ✅ | — | — | — | — | — | ✅🔒 | — | Nút `Duyệt luân chuyển` / `Luân chuyển trực tiếp` |
| **Lập đoàn Đánh giá / Xác nhận hoàn thành / Xuất 5 phiếu ĐG** (`edit`/`export`) | `evaluation.manage` | ✅ | — | 👤 | — | ✅ | — | — | — | Nút `Đoàn đánh giá` (trước đây không phân quyền → khóa chặt cho NXL & LĐĐV) |
| **Quản lý Lấy mẫu PT7 & Xuất BBLV/BCĐG PT7** (`edit`/`export`) | `sampling.manage` | ✅ | — | 👤🔒 | — | ✅🔒 | — | — | — | Nút `Lấy mẫu PT7` (chỉ hiện khi hồ sơ có sản phẩm PT=7) |
| **Xuất Phiếu đánh giá hồ sơ (PĐG) & Phiếu ĐXPD** (`export`) | `dossier.export_pdg` | ✅ | — | 👤 | 👤 | ✅ | ✅ | ✅ | — | Nút `Xuất PĐG`, `Xuất Phiếu ĐXPD` |
| **Chuyển Thẩm định nội bộ (TĐNB)** (`submit`) | `batch.submit_tdnb` | ✅ | — | 👤🔒 | — | — | — | — | — | Nút `Chuyển thẩm định` (chỉ khi `Đang xử lý` / trả lại & đã pass validate) |
| **Thẩm định nội bộ: Nhất trí / Chưa nhất trí** (`approve`) | `batch.review_tdnb` | ✅ | — | — | 👤🔒 | — | — | — | — | Nút `Thẩm định nhất trí` / `Chưa nhất trí` (chỉ khi `Đang thẩm định`) |
| **Chuyển Phê duyệt nội bộ (PDNB)** (`submit`) | `batch.submit_pdnb` | ✅ | — | 👤🔒 | — | — | — | — | — | Nút `Chuyển PDNB` (bắt buộc tất cả SP trong đợt đã `Thẩm định nhất trí`) |
| **Thu hồi gửi PDNB** (`revoke`) | `batch.revoke_pdnb` | ✅ | — | 👤🔒 | — | — | — | — | — | Nút `Thu hồi gửi PDNB` (chỉ khi `Chờ phê duyệt nội bộ`) |
| **Phê duyệt nội bộ: Chuyển TĐTT / Từ chối** (`approve`) | `batch.approve_pdnb` | ✅ | — | — | — | ✅🔒 | — | — | — | Nút `Chuyển TĐTT` / `Không phê duyệt` (khi `Chờ phê duyệt nội bộ`) |
| **Thu hồi gửi TĐTT** (`revoke`) | `batch.revoke_tdtt` | ✅ | — | — | — | ✅🔒 | — | — | — | Nút `Thu hồi TĐTT` (chỉ khi `Chờ thẩm định tập trung`, chưa mở xử lý) |
| **Thẩm định tập trung: Duyệt cấp số GCN/TBP / Không nhất trí** (`approve`) | `batch.approve_tdtt` | ✅ | — | — | — | — | ✅🔒 | — | — | Tab/Nút `Cấp GCN & TBP` / `Không nhất trí` (khi `Đang thẩm định tập trung`) |
| **Thu hồi Phê duyệt đã cấp số** (`revoke`) | `batch.revoke_approval` | ✅ | — | — | — | — | ✅🔒 | ✅🔒 | — | Chức năng mới chính thức tăng `so_lan_thu_hoi_pd += 1` (chưa trả GCN) |
| **Chuyển trạng thái `Chờ nộp phí`** (`submit`) | `fee.send_payment_notice` | ✅ | — | 👤🔒 | — | — | — | — | — | Nút `Chuyển chờ nộp phí` (sau khi đã cấp GCN/TBP) |
| **Xác nhận `Đã trả GCN`** (`complete`) | `certificate.deliver` | ✅ | ✅🔒 | — | — | — | — | — | — | Nút `Đã trả GCN` (chỉ khi `Đã nộp phí` & đã gán `so_serial_phoi_gcn`) |
| **Dừng xử lý hồ sơ / Khôi phục hồ sơ dừng** (`stop`/`resume`) | `dossier.stop` / `dossier.resume` | ✅ | — | 👤* | — | ✅ | — | ✅ | — | *NXL chỉ được yêu cầu/dừng khi `Đang xử lý`; chỉ LĐĐV/LĐTT/Admin được khôi phục |
| **Ý kiến nội bộ & Trao đổi DN** (`view`/`create`/`edit`/`delete`) | `comment.internal.*`, `comment.external.*` | ✅ | ✅* | 👤 | 👤 | ✅ | ✅ | ✅ | — | Theo quyền vai trò + cờ cấu hình hệ thống (`tblcauhinh`); chỉ tác giả hoặc `SUPER_ADMIN` được sửa/xóa ý kiến của mình |

### 3.2. Nhóm Báo giá, Báo phí, Hóa đơn, Xuất GCN & Báo cáo

| Chức năng / Hành động | Mã quyền Backend (`permission_code`) | `SUPER_ADMIN` | `TIEP_NHAN` | `CHUYEN_VIEN_XL` | `THAM_DINH_NB` | `LANH_DAO_DV` | `THAM_DINH_TT` | `LANH_DAO_TT` | `KE_TOAN` | Frontend Menu / Nút bấm |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **Tính & Xuất Báo giá** (`view`/`export`) | `quote.export` | ✅ | ✅ | 👤 | — | ✅ | — | — | ✅ | Nút `Báo giá` trên thanh công cụ |
| **Xem & Xuất Thông báo phí (Word/PDF)** (`view`/`export`) | `fee.view`, `fee.export` | ✅ | ✅ | 👤 | 👤 | ✅ | ✅ | ✅ | ✅ | Nút `Thông báo phí` trong chi tiết hồ sơ |
| **Tính lại / Chỉnh sửa dòng phí & Ghi chú TBP** (`edit`) | `fee.edit` | ✅ | — | 👤🔒 | — | — | ✅🔒 | — | — | Chỉ cho sửa khi TBP ở trạng thái dự thảo (`is_draft = 1`) và HS ở giai đoạn xử lý/thẩm định |
| **Nhập Hóa đơn VAT & Xác nhận `Đã nộp phí`** (`approve`) | `invoice.confirm_paid` | ✅ | — | — | — | — | — | — | ✅🔒 | Menu/Nút `Cập nhật hóa đơn & Nộp phí` (chỉ trạng thái chờ nộp phí) |
| **Xem trước PDF & Xuất GCN (Word/PDF)** (`export`) | `certificate.export` | ✅ | ✅ | 👤 | 👤 | ✅ | ✅ | ✅ | — | Nút `Xem PDF GCN`, `Xuất GCN` |
| **Tra cứu hồ sơ & Xuất Excel 55 trường** (`view`/`export`) | `search.view`, `search.export_55` | ✅ | ✅ | 👤 | 👤 | ✅ | ✅ | ✅ | ✅ | Menu `Tra cứu hồ sơ` (tự động giới hạn theo Data Scope của Role!) |
| **Xuất danh sách tiếp nhận sang PCN** (`export`) | `report.export_pcn` | ✅ | ✅ | — | — | ✅ | — | ✅ | — | Menu `Xuất phiếu sang PCN` (lọc đúng theo miền) |
| **Báo cáo Kế toán (Doanh thu, Bảng kê HĐ, Theo dõi phí)** (`view`/`export`) | `report.accounting` | ✅ | — | — | — | ✅ | — | ✅ | ✅ | Menu `Báo cáo Kế toán` (fix lỗ hổng cũ ai cũng xem được!) |
| **Báo cáo Hồ sơ chưa cấp GCN / Quá hạn** (`view`/`export`) | `report.pending_gcn` | ✅ | ✅ | — | — | ✅ | ✅ | ✅ | — | Menu `Báo cáo HS chưa cấp GCN` (lọc theo Data Scope) |
| **Cảnh báo lủng số GCN / TBP** (`view`) | `report.sequence_gaps` | ✅ | — | — | — | ✅ | ✅ | ✅ | ✅ | Trang mới hiển thị cảnh báo lủng số chính xác (`gap > 1`) |
| **Tiện ích Ghép / Tách PDF** (`use`) | `tool.pdf_merge_split` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | Menu `Tiện ích PDF` (xử lý an toàn, chặn Path Traversal) |

### 3.3. Nhóm Quản trị Danh mục (Master Data) & Hệ thống

| Module Danh mục / Hệ thống | Mã quyền (`view` / `create` / `edit` / `delete` / `approve`) | `SUPER_ADMIN` | User thường (tất cả Role nghiệp vụ) | `QUAN_LY_DM` (theo cờ chi tiết `tblcanbo`) | Ghi chú bảo mật & Frontend UI |
|---|---|---|---|---|---|
| **Doanh nghiệp (`tbldn1/2/3`)** | `catalog.dn.view`, `.create`, `.edit`, `.delete`, `.approve` | Full | `view`, `create` (tạo mới ở trạng thái `Chưa duyệt`) | `quyendn`: `edit`, `delete`*, `approve` | *Cấm xóa DN đã có `maquanly` (CODE) hoặc đang gắn hồ sơ |
| **Cấp / Xóa mã CODE DN (`FrmCode`)** | `catalog.dn.request_code`, `catalog.dn.issue_code` | Full | `request_code` (gửi mail yêu cầu cấp CODE) | `quyencn`: `issue_code`, sửa `ngayindau`, xóa CODE | Ẩn nút `Cấp CODE` nếu không có `quyencn`, ẩn `Gửi yêu cầu` nếu đã có `quyencn` |
| **Tên sản phẩm (`tbltensp`, `tblnhomsp`)** | `catalog.product.view`, `.create`, `.edit`, `.delete`, `.approve` | Full | `view`, `create` (`Chưa duyệt` + gửi mail duyệt) | `quyensp`: `edit`, `delete`, `approve` | Không cho sửa/xóa SP nếu không có `quyensp` |
| **Quy chuẩn kỹ thuật (`tblqcvn`)** | `catalog.qcvn.view`, `.create`, `.edit`, `.delete` | Full | `view` | **`quyenqc`**: `create`, `edit`, `delete` | **Fix bug cũ:** Dùng đúng `quyenqc` thay vì dùng nhầm `quyensp` |
| **Chứng chỉ ISO / Nhà máy (`tblchungchi`)** | `catalog.iso.view`, `.create`, `.edit`, `.delete`, `.approve` | Full | `view`, `create` (`Chưa duyệt`) | `quyeniso`: `edit`, `delete`, `approve` | Cảnh báo màu vàng (<50 ngày) / đỏ (hết hạn) |
| **Hãng sản xuất (`tblhsx1`)** | `catalog.manufacturer.view`, `.create`, `.edit`, `.delete`, `.approve` | Full | `view`, `create` (`Chưa duyệt`) | **`quyenhsx`**: `edit`, `delete`, `approve` | **Fix lỗ hổng cũ:** Kích hoạt kiểm tra `quyenhsx` |
| **Đơn vị đo kiểm (`tbldvdk`)** | `catalog.lab.view`, `.create`, `.edit`, `.delete`, `.approve` | Full | `view`, `create` (`Chưa duyệt`) | **`quyendvdk`**: `edit`, `delete`, `approve` | **Fix lỗ hổng cũ:** Kích hoạt kiểm tra `quyendvdk` & hiển thị đủ cột `qdcd`, `thoihan`, `duyet` |
| **Serial phôi GCN (`tblserialgcn`)** | `catalog.serial.view`, `.generate`, `.assign`, `.delete` | Full | `view` (chỉ xem trạng thái) | `quyenseri`: `generate`, `assign`, `delete` (từng dòng/lô chọn) | Bỏ nút xóa toàn bộ kho phôi chưa dùng |
| **Ngày nghỉ Lễ / Tết (`tblletet`)** | `system.holiday.view`, `.manage` | Full | `view` | `LANH_DAO_TT` / `SUPER_ADMIN`: `manage` | **Fix lỗ hổng cũ:** Chặn user thường tự ý sửa ngày lễ |
| **Quản lý Cán bộ & Phân quyền** | `system.user.manage`, `system.rbac.manage` | Full | Chỉ tự đổi mật khẩu (`auth.change_password`) | — | Quản lý đủ **100% quyền** (fix lỗi `frmCanbo` thiếu 8/16 cột quyền và `frmPhanQuyenGv` ai cũng mở được) |
| **Cấu hình hệ thống (`tblcauhinh`, biểu phí, TK ngân hàng, lãnh đạo ký)** | `system.config.manage` | Full | Chỉ đọc cấu hình công khai | — | Số hóa cấu hình thay cho Windows Registry cục bộ |
| **Nhật ký hệ thống (`tbllog`, `cnhq_status_history`)** | `system.audit_log.view` | Full | — (chỉ xem lịch sử hồ sơ mình có quyền xem) | `LANH_DAO_TT`: xem toàn bộ | Bổ sung lọc theo người dùng, hành động, ngày, hồ sơ |

---

## 4. Cơ chế thực thi trên Frontend (Vue 3 + Pinia + Vue Router) & Backend (PHP 8.1)

1. **API `/api/v1/auth/me`:** Trả về `user` (id, hoten, email, ma_i, abc, phongban), `roles[]`, `permissions[]`, `data_scope`, và `config` (quyền ý kiến, thông tin ký).
2. **Vue Router Guard (`beforeEach`):** Mỗi route khai báo `meta: { permission: 'report.accounting' }`. Nếu thiếu quyền → điều hướng trang `403 Forbidden`.
3. **Composable `usePermission()`:** Cung cấp `can(permission)`, `canAny([...])`, `canTransition(dossier, action)` để ẩn/hiện Sidebar Menu và các nút bấm hành động trên từng dòng dữ liệu theo đúng **Vai trò + Quyền sở hữu + Trạng thái hồ sơ**.
4. **PHP Backend Enforcement:** Không bao giờ tin tưởng trạng thái ẩn/hiện ở Frontend. Mọi endpoint đều kiểm tra lại cả 3 lớp (`AuthMiddleware` → `PermissionMiddleware` → `PolicyGuard`), trả chuẩn HTTP `401` / `403` / `409 Conflict` (nếu trạng thái hồ sơ đã thay đổi bởi người khác).
