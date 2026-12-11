# Kế hoạch Chuyển đổi Toàn diện VB.NET -> Web App (`MIGRATION_PLAN.md`)

> **Mục tiêu:** Chuyển đổi toàn bộ hệ thống quản lý Chứng nhận Hợp quy (`ChungNhanTools` — 68 Form VB.NET + MySQL) sang Web App hiện đại với **Vue 3** (Composition API, Vite, Pinia, Vue Router, Tailwind CSS, PrimeVue) và **PHP 8.1.0 thuần dùng PDO**, tối ưu triển khai trực tiếp trên **Shared Hosting** (không phụ thuộc Composer CLI), đảm bảo chạy song song an toàn với bản VB.NET đến ngày cắt chuyển.

---

## 1. Kiến trúc Triển khai Tối ưu cho Shared Hosting

### 1.1. Cấu trúc thư mục dự kiến trong `new_webapp/`

```text
new_webapp/
├── backend/                          # PHP 8.1.0 thuần (upload trực tiếp lên hosting, không cần Composer CLI)
│   ├── config/                       # Đặt NGOÀI public_html trên hosting (chứa DB, SMTP, JWT/Session secret)
│   │   ├── app.php
│   │   ├── database.php
│   │   └── env.example.php
│   ├── src/
│   │   ├── Core/                     # Autoloader PSR-4 tự viết (15 dòng), Router, Request, Response, Database(PDO)
│   │   ├── Middleware/               # AuthMiddleware, PermissionMiddleware, CsrfMiddleware, CorsMiddleware
│   │   ├── Policies/                 # DossierPolicy, WorkflowStateGuard (kiểm tra Data Scope + State Machine)
│   │   ├── Controllers/              # REST Controllers theo module nghiệp vụ
│   │   ├── Services/                 # FeeCalculatorService, DeadlineService, CertificateCodeService,
│   │   │                             # CounterService (FOR UPDATE), DocxTemplateService, ExcelService,
│   │   │                             # QrCodeService, MailService, LegacySyncService (Dual-Write tblcnhq)
│   │   └── Repositories/             # 100% PDO Prepared Statements (EMULATE_PREPARES = false)
│   ├── storage/
│   │   ├── templates/                # Mẫu .docx/.xlsx (gcn.docx, gcnnew.docx, tbp.docx, bg1.docx, pdghs.docx...)
│   │   ├── exports/                  # File tạm tự dọn theo cron
│   │   └── logs/                     # Error & sync logs
│   ├── cli/                          # Script chạy qua cPanel Cron: backfill_cnhq.php, pull_vbnet_sync.php, send_mail_queue.php
│   └── public/                       # Trỏ vào public_html/api/
│       ├── index.php                 # Front controller duy nhất
│       └── .htaccess                 # Rewrite mọi request /api/v1/* về index.php
└── frontend/                         # Vue 3 + Vite + Pinia + Vue Router + Tailwind CSS + PrimeVue
    ├── src/
    │   ├── api/                      # Axios/Fetch client + interceptors (401/403/409)
    │   ├── stores/                   # Pinia: authStore, dossierStore, catalogStore, uiStore
    │   ├── router/                   # Vue Router + Navigation Guards (meta.permission)
    │   ├── composables/              # usePermission, useWorkflow, useDateFormat, useMoneyFormat
    │   ├── layouts/                  # MainLayout (Sidebar + Topbar + Breadcrumb)
    │   ├── views/                    # Các trang nghiệp vụ (ánh xạ từ Form VB.NET)
    │   └── components/               # Dialog/Drawer dùng chung (PrimeVue DataTable, Dialog, MultiSelect...)
    └── dist/                         # Build tĩnh (`npm run build`) -> copy thẳng vào public_html/
```

### 1.2. Giải pháp Xử lý Văn bản (Word / Excel / PDF / QR) KHÔNG cần Composer CLI
- **Xuất Word (`.docx` — GCN, TBP, Báo giá, Phiếu nhận, PĐG, Đoàn ĐG, Lấy mẫu):**
  - Toàn bộ nghiệp vụ in của VB.NET dựa trên **thay thế placeholder `#tag`**, nhân bản dòng bảng (`AddOneCell`), xóa đoạn/hình (`DelSharp`), xử lý in nghiêng `*en*...*en#` và chèn ảnh PNG QR Code.
  - Trên PHP 8.1 Shared Hosting (luôn bật sẵn extension `zip`, `xml`, `dom`, `gd`), xây dựng **`DocxTemplateService` thuần PHP dựa trên `ZipArchive` + `DOMDocument`** (~400 dòng, 0 dependency ngoài) xử lý chính xác ở mức XML Run (fix luôn lỗi tách Run `*en*...*en#` của GemBox!).
- **Xem trước PDF & Ghép/Tách PDF:**
  - **Xem trước GCN/Phiếu:** Render HTML/CSS chuẩn khổ A4 (hoặc PDF tạo bằng `pdf-lib` ngay trên trình duyệt Vue 3 / thư viện pure-PHP đóng gói 1 folder không cần CLI như TCPDF/mPDF nếu cần tải PDF chuẩn từ server).
  - **Ghép / Tách PDF (`frmGhepCutPdf`):** Thực hiện trực tiếp trên **trình duyệt bằng `pdf-lib`** (JS client-side) — **nhanh tức thì, không tốn RAM/timeout/upload trên Shared Hosting**, và loại bỏ hoàn toàn rủi ro Path Traversal trên server!
- **Xuất / Nhập Excel (`.xlsx`):**
  - Xuất/nhập bằng thư viện thuần PHP đóng gói sẵn trong `backend/vendor_static/` (VD `SimpleXLSX` / `SimpleXLSXGen` — mỗi thư viện chỉ 1–2 file `.php`, zero Composer) hoặc **SheetJS (`xlsx`)** cho preview/validate ngay trên Vue 3 trước khi gửi JSON chuẩn lên API!
- **QR Code tra cứu GCN:**
  - Gọi API `POST https://api-dashboard.tqc.gov.vn/api/qr/generate` bằng PHP `cURL` với `json_encode()` (fix JSON Injection) + vẽ ảnh QR PNG tròn kèm logo `tqc.jpg` bằng extension `gd` của PHP (hoặc SVG/Canvas trên Frontend).

---

## 2. Bản đồ Chuyển đổi 100% Form VB.NET -> Trang / Dialog Web (Vue 3)

> Tổng cộng **68 Form** (không tính file `.Designer`) trong `old_vbnet/ChungNhanTools/` được phân loại rõ: **Chuyển đổi & Hợp nhất (58 Form → ~22 Trang/Dialog Vue 3 khoa học)** và **Loại bỏ (10 Form rác / chết / rủi ro bảo mật)**.

### 2.1. Nhóm Hệ thống, Xác thực & Bảng điều khiển (11 Form)

| Form VB.NET cũ | Route / Component Vue 3 mới | Hình thức & Ghi chú chuyển đổi |
|---|---|---|
| `frmLogin` | `/login` (`LoginView.vue`) | Đăng nhập HTTPS, Session Cookie `HttpOnly`, kiểm tra `trangthai = 'Enable'`, bắt buộc đổi mật khẩu nếu đang dùng pass mặc định. |
| `frmMain` | `/` (`DossierListView.vue` + `MainLayout.vue`) | Sidebar phân nhóm theo RBAC + PrimeVue `DataTable` server-side pagination/filter, tab lọc trạng thái động, tô màu quá hạn/chưa đọc (fix bug `Select Case "A"`). |
| `frmChangePass` | Modal `ChangePasswordDialog.vue` (từ Topbar) | Tự đổi mật khẩu (Argon2id/Bcrypt), cấm đặt lại pass mặc định. |
| `frmCanbo` | `/admin/users` (`UserManagementView.vue`) | Quản lý Cán bộ + gán Role & **đủ 100% quyền chi tiết** (fix thiếu 8/16 quyền & lỗi ghi đè `ma_i`), Reset mật khẩu tạo mật khẩu ngẫu nhiên gửi mail. |
| `frmPhanQuyenGv` | Gộp vào `/admin/users` & `/admin/rbac` (`RbacManagementView.vue`) | Chỉ `SUPER_ADMIN` truy cập (vá lỗ hổng leo thang đặc quyền), có gửi email thông báo & ghi Audit Log. |
| `frmChangeAdmin` | Gộp thành nút `Chuyển giao Super Admin` trong `/admin/users` | Xác nhận mật khẩu hiện tại + chuyển vai trò an toàn trong transaction. |
| `frmCauHinh` | `/admin/settings` (`SystemSettingsView.vue`) | Số hóa cấu hình dùng chung toàn hệ thống (Lãnh đạo ký, chức danh, TK ngân hàng, quyền ý kiến `tblcauhinh`, mốc biểu phí, số ngày deadline) thay cho Windows Registry cục bộ. |
| `frmLeTet` | `/admin/holidays` (`HolidayListView.vue`) | CRUD đầy đủ ngày lễ/tết (bổ sung Sửa/Xóa + phân quyền `SUPER_ADMIN`/`LANH_DAO_TT`). |
| `frmLog` | `/admin/audit-logs` (`AuditLogView.vue`) | Xem nhật ký `tbllog` + `cnhq_status_history`, lọc theo user/hành động/khoảng ngày (fix lỗi hiển thị trùng cột `created`). |
| `frmThongBao` | Component `ValidationSummaryDialog.vue` | Hộp thoại hiển thị chi tiết danh sách lỗi/cảnh báo validate (dùng cho Import Excel & chuyển bước). |
| `frmEmail` | **LOẠI BỎ** (Dead form) | Cấu hình SMTP đưa vào file config server an toàn. |

### 2.2. Nhóm Tiếp nhận, Chỉnh sửa Hồ sơ & Tra cứu (16 Form)

| Form VB.NET cũ | Route / Component Vue 3 mới | Hình thức & Ghi chú chuyển đổi |
|---|---|---|
| `frmTiepNhan` | `/dossiers/create` (`DossierIntakeView.vue`) + Drawer `AddProductDrawer.vue` | Tiếp nhận hồ sơ mới (cấp số bằng `cnhq_counters` `FOR UPDATE`), thêm sản phẩm vào HS đang `Đăng ký mới`, Import Excel có bảng preview & validate đầy đủ. |
| `frmTiepNhanEdit1` | `/dossiers/:id` (`DossierDetailView.vue`) | **Trang trung tâm:** chia tab rõ ràng: (1) Thông tin chung HS & DN (`cnhq_dossiers`), (2) Danh sách Sản phẩm & Kỹ thuật (`cnhq_products`), (3) Ý kiến nội bộ & Trao đổi DN, (4) Đợt phê duyệt & TBP, (5) Lịch sử trạng thái. |
| `frmTiepNhan_Phieu` | Modal `ReceiptPrintDialog.vue` (trong `DossierDetailView`) | Chọn 8 mục `hsgom` chuẩn (fix bug lệch index), ghi chú, xem QR, xuất `.docx`/in Phiếu tiếp nhận (fix lỗi `#tt` & `#nguoitn`). |
| `frmAddDoanhNghiep` | Modal `SelectEnterpriseDialog.vue` | Chọn lại bộ DN1 → DN2 → NLH cho toàn hồ sơ `cnhq_dossiers` (fix bug ghi đè `ma_so_dn` bằng MST DVBP!). |
| `frmAddTenSanPham` | Modal `ProductQcvnDialog.vue` | Chọn Tên SP + MultiSelect QCVN (`cnhq_product_qcvns`), tự tính mã PPP & ghi chú QCVN theo mốc ngày tiếp nhận (TT29/TT36). |
| `frmAddChungChi` | Bảng con `ProductFactoriesEditor.vue` (trong chi tiết SP) | Thêm/Sửa/Xóa danh sách Nhà máy & Chứng chỉ ISO dạng bảng 1-N (`cnhq_product_factories`), cảnh báo ISO sắp hết hạn (<50 ngày / hết hạn). |
| `frmAddKqdk` | Bảng con `ProductTestReportsEditor.vue` (trong chi tiết SP) | Thêm/Sửa/Xóa danh sách Kết quả đo kiểm 1-N (`cnhq_product_test_reports`), validate định dạng ngày chuẩn. |
| `frmAddTkhq` | Section `ProductPt7Editor.vue` (trong chi tiết SP khi PT=7) | Quản lý thông tin Lô hàng PT7 (`cnhq_product_pt7_lots`) + bảng con động nhiều TKHQ & Hóa đơn PT7 (`cnhq_product_pt7_docs`, fix lỗi mất hóa đơn PT7). |
| `frmTTBS` | Component `AdditionalInfoPicker.vue` | Chọn mẫu từ `tblttbs` nối thêm vào textarea mà không xóa chữ gõ tay. |
| `frmCopySp` | Modal `CopyProductDialog.vue` | Nhân bản sản phẩm sạch (chỉ copy thông tin kỹ thuật, không copy `idpheduyet`/`so_gcn`/KQĐK riêng, cấp `stt` nguyên tử). |
| `frmCombo` | Modal `ComboSettingDialog.vue` | Chọn Hình thức Combo, tự động bật/tắt `cap_tbp` đúng cả 2 chiều. |
| `frmTraCuuHs` | `/search` (`DossierSearchView.vue`) | Tra cứu nâng cao (QCVN qua bảng chuẩn hóa `cnhq_product_qcvns`, HS Code, DN, ngày cấp GCN) + xuất Excel 55 trường tôn trọng Data Scope & filter hiện hành. |
| `frmTiepNhan - Copy`, `frmTiepNhanEdit`, `frmTiepNhanEdit2`, `frmXuLyHs` | **LOẠI BỎ** (Dead / không compile) | Đã hợp nhất hoàn toàn vào `DossierIntakeView` & `DossierDetailView`. |

### 2.3. Nhóm Quy trình Xử lý, Đánh giá, Lấy mẫu, Thẩm định & Phê duyệt (15 Form)

| Form VB.NET cũ | Route / Component Vue 3 mới | Hình thức & Ghi chú chuyển đổi |
|---|---|---|
| `frmGiaoXuLy` | Modal `AssignDossierDialog.vue` | Chọn NXL, NTĐ (kèm bảng tải công việc hiện tại), tự tính deadline thống nhất theo `tblletet` + PT (fix thiếu PT3 & hardcode lễ 2026). |
| `frmGiaHanXL` | Modal `DeadlineExtensionDialog.vue` | NXL đề nghị gia hạn / LĐTT duyệt hoặc từ chối (reset `deadline_new = NULL` khi từ chối). |
| `frmLuanChuyen` & `frmLuanChuyenHs` | Modal `TransferDossierDialog.vue` + trang `/transfers` | Hợp nhất 2 form thành 1 quy trình Đề nghị / Duyệt / Từ chối / Luân chuyển trực tiếp; lưu từng bản ghi lịch sử riêng không ghi đè lần cũ. |
| `frmDoanDg` | Tab/Modal `EvaluationTeamDialog.vue` | Lập đoàn đánh giá (Trưởng đoàn, Thành viên, Lái xe — fix lệch index email!), xác nhận hoàn thành, gửi email thật (fix thiếu `bSendMail = True`), xuất 5 file Word (PĐX, KHĐG, QĐCT, BBLV, BCĐG). |
| `frmLaymau` | Modal `SamplingPt7Dialog.vue` | Sinh danh sách mẫu theo `tbllaymau`, nhập serial & chọn mẫu niêm phong (`tbllaymau2`), lưu xong mới đồng bộ ngược `cnhq_product_test_reports` trong cùng transaction, xuất BBLV/BCĐG kèm phụ lục. |
| `frmPdg` | Modal `ExportPdgDialog.vue` | Chọn SP xuất Word Phiếu đánh giá hồ sơ kèm lịch sử ý kiến & tổng phí chính xác. |
| `frmDXPD` | Modal `ExportDxpdDialog.vue` | Xem trước & xuất Phiếu đề xuất ký duyệt. |
| `frmChuyenTDNB` | Modal `SubmitTdnbDialog.vue` | Chọn SP, thiết lập `cap_gcn` / `cap_tbp`, tự động sinh `batch_code` duy nhất, tăng `so_lan_chuyen_tdnb`, và tính phí dự thảo `/DT` cho mọi đợt có `cap_tbp = 1`. |
| `frmChuyen` | Modal `ReviewTdnbDialog.vue` | NTĐ chọn SP theo `product_id` (bỏ parse chuỗi `". "`), duyệt `Thẩm định nhất trí` hoặc trả lại `Thẩm định chưa nhất trí`, gửi email đúng chiều `To = NXL`. |
| `frmChuyenPDNB` | Modal `SubmitPdnbDialog.vue` | NXL chuyển đợt đã `Thẩm định nhất trí` sang `Chờ phê duyệt nội bộ`, ghi đầy đủ lịch sử `cnhq_status_history` & `tblykienxl`. |
| `frmChuyenTDTT` | Modal `ApprovePdnbDialog.vue` | LĐĐV duyệt chuyển TĐTT (ghi `time_gui_tdtt`) hoặc từ chối (bắt buộc nhập lý do khác mẫu rỗng) theo đúng `batch_id`. |
| `frmPheDuyet` | `/approvals` (`CentralApprovalView.vue`) + Modal `ApproveTdttDialog.vue` | Cán bộ TĐTT xem hàng đợi TĐTT, cấp số GCN & số TBP nguyên tử trong transaction (`cnhq_counters FOR UPDATE`), tính đúng hạn GCN cả PT1/PT3/PT5, hỗ trợ từ chối & thu hồi phê duyệt có kiểm soát. |
| `frmYKien1` & `frmYKien2` | Panel `DossierCommentsPanel.vue` (2 tab: *Nội bộ* & *Trao đổi DN*) | CRUD ý kiến theo `tblykienxl.id` & quyền tác giả, gửi email thông báo an toàn, nút *Dừng xử lý* (kèm cơ chế *Khôi phục* cho Lãnh đạo). |

### 2.4. Nhóm Báo giá, Báo phí, Hóa đơn, Xuất GCN, Báo cáo & Tiện ích PDF (13 Form)

| Form VB.NET cũ | Route / Component Vue 3 mới | Hình thức & Ghi chú chuyển đổi |
|---|---|---|
| `frmBaogia` | Modal `QuoteDialog.vue` | Tính & xuất Word Thông báo giá dùng **chung `FeeCalculatorService`** và cấu hình TK ngân hàng mới (fix lệch đơn giá với TBP). |
| `frmBaoPhi` | Modal `FeeNoticeDialog.vue` (trong `DossierDetailView`) | Xem/tính lại/chỉnh sửa dòng phí (`cnhq_fee_notice_items`), tính VAT 10% bằng `DECIMAL`, đọc tiền bằng chữ chuẩn, xuất Word TBP. |
| `frmBaoPhi_Add`, `frmTbp` | **HỢP NHẤT / LOẠI BỎ** | Thêm dòng phí thủ công gộp trực tiếp thành nút `+ Thêm khoản phí` trong `FeeNoticeDialog`; `frmTbp` cũ bỏ (thay bởi `FeeNoticeDialog`). |
| `frmHoaDon` | `/accounting/invoices` (`InvoiceManagementView.vue`) | Danh sách TBP chờ nộp phí / đã nộp phí; nhập số hóa đơn, ngày hóa đơn, hình thức thanh toán hàng loạt (fix bug `Me.Close()` trong vòng lặp & chặn ghi đè `'Hoàn thành'`). |
| `frmExportGcn` & `frmPdfViewer` | Modal `CertificatePreviewExportDialog.vue` | Xem trước GCN & tải `.docx`/`.pdf` hỗ trợ cả mẫu cũ (`< 01/07/2026`) và mẫu mới TT14/2026 (`>= 01/07/2026`), fix lỗi PT5, lỗi dịch `"lottery"`, tự động gắn dấu CR & QR Code. |
| `frmReport` | `/reports/accounting` (`AccountingReportView.vue`) | Dashboard doanh thu, Bảng kê hóa đơn bán ra, Theo dõi thu phí năm, Hồ sơ quá hạn 7 ngày (fix 100% lỗi Cartesian Join nhân gấp N lần doanh thu & bổ sung PT3). |
| `FrmReportHsChuaCapGcn` | `/reports/pending-gcn` (`PendingGcnReportView.vue`) | Chọn cột động & xuất Excel 3 sheet MB/MN/MT đúng điều kiện `ngay_cap_gcn IS NULL` (kèm tab mới **Cảnh báo lủng số GCN/TBP**). |
| `frmExportToPcn` | Nút/Modal `ExportToPcnDialog.vue` trong `/reports` | Xuất Excel danh sách tiếp nhận theo ngày & đúng miền, tính ngày dự kiến trả bằng `DeadlineService`. |
| `frmGhepCutPdf` | `/tools/pdf` (`PdfToolsView.vue`) | Ghép/Tách PDF kèm trang mục lục bằng `pdf-lib` ngay trên trình duyệt (an toàn, không tải nặng hosting). |
| `frmExport`, `frmViewDocx` | **LOẠI BỎ** | Bỏ chạy SQL tự do (`frmExport` lỗ hổng bảo mật nghiêm trọng) và viewer cục bộ (`frmViewDocx`). |

### 2.5. Nhóm Danh mục Hệ thống — Master Data (13 Form)

| Form VB.NET cũ | Route / Component Vue 3 mới | Hình thức & Ghi chú chuyển đổi |
|---|---|---|
| `frmDn`, `frmDn1`, `frmDn2`, `frmNLH`, `FrmCode` | `/catalogs/enterprises` (`EnterpriseCatalogView.vue`) + Modals | Giao diện Master-Detail 3 cấp (`tbldn1` → `tbldn2` → `tbldn3`), Duyệt DN, Yêu cầu cấp CODE / Cấp CODE nguyên tử theo `id` (fix race condition `FrmCode` & bug `btAdd1`). |
| `frmTenSanPham`, `frmTenSpMoi` | `/catalogs/products` (`ProductCatalogView.vue`) | CRUD & Duyệt Tên sản phẩm (`tbltensp`), liên kết nhóm SP (`tblnhomsp`) & QCVN mặc định. |
| `frmQcvn1` | `/catalogs/qcvn` (`QcvnCatalogView.vue`) | CRUD Quy chuẩn kỹ thuật (`tblqcvn`), đơn giá cũ/mới, ghi chú TT29/TT36 — phân quyền đúng `quyenqc`. |
| `frmChungChi` | `/catalogs/iso-certificates` (`IsoCatalogView.vue`) | CRUD & Duyệt Chứng chỉ ISO/Nhà máy (`tblchungchi`), cảnh báo hết hạn, reload ngay sau duyệt. |
| `frmHangSanXuat` | `/catalogs/manufacturers` (`ManufacturerCatalogView.vue`) | CRUD & Duyệt Hãng sản xuất (`tblhsx1`), kích hoạt phân quyền `quyenhsx`. |
| `frmDvdk` | `/catalogs/labs` (`LabCatalogView.vue`) | CRUD & Duyệt Đơn vị đo kiểm (`tbldvdk`) đầy đủ các cột (`qdcd`, `thoihan`, `nguoi_lien_he`, `duyet`), kích hoạt `quyendvdk`. |
| `frmSerialGcn` | `/catalogs/certificate-serials` (`SerialGcnView.vue`) | Sinh dải serial phôi mới, gán phôi cho GCN đã cấp (atomic `WHERE da_su_dung = 0`), bỏ nút xóa hàng loạt toàn kho phôi. |
| `frmHesonhom` | **LOẠI BỎ** (Form rỗng, không compile) | Không sử dụng trong thực tế. |

---

## 3. Danh sách Toàn bộ REST API Endpoints (PHP 8.1 PDO)

> Tiền tố chung: `/api/v1`. Định dạng JSON thống nhất `{ "success": true, "data": ..., "meta": ... }` hoặc `{ "success": false, "error": { "code": "...", "message": "...", "details": ... } }`.

### 3.1. Xác thực & Phiên làm việc (`Auth`)
| Method | Endpoint | Mô tả | Quyền |
|---|---|---|---|
| `POST` | `/api/v1/auth/login` | Đăng nhập (check `trangthai='Enable'`, nâng cấp MD5 -> Argon2id/Bcrypt) | Public |
| `POST` | `/api/v1/auth/logout` | Đăng xuất & hủy session | Authenticated |
| `GET` | `/api/v1/auth/me` | Lấy thông tin user, roles, permissions, data_scope, cấu hình ký | Authenticated |
| `POST` | `/api/v1/auth/change-password` | Tự đổi mật khẩu (cấm đặt mật khẩu mặc định) | Authenticated |

### 3.2. Hồ sơ & Tiếp nhận (`Dossiers` & `Products`)
| Method | Endpoint | Mô tả | Quyền |
|---|---|---|---|
| `GET` | `/api/v1/dossiers` | Danh sách hồ sơ (phân trang, lọc theo trạng thái, miền, hạn xử lý, tìm kiếm) | `dossier.view` |
| `GET` | `/api/v1/dossiers/status-counts` | Đếm số lượng hồ sơ theo từng trạng thái cho menu Sidebar | `dossier.view` |
| `POST` | `/api/v1/dossiers` | Đăng ký mới hồ sơ (cấp số nguyên tử `cnhq_counters` + tách ký hiệu + dual-write) | `dossier.create` |
| `POST` | `/api/v1/dossiers/import-excel` | Validate (`dry_run=true`) và Import hàng loạt hồ sơ từ Excel | `dossier.create` |
| `GET` | `/api/v1/dossiers/{id}` | Chi tiết đầy đủ hồ sơ + danh sách sản phẩm + batches + evaluation + fee notices | `dossier.view` |
| `PUT` | `/api/v1/dossiers/{id}` | Cập nhật thông tin chung hồ sơ / doanh nghiệp / đơn vị báo phí / NLH | `dossier.edit_detail` |
| `DELETE` | `/api/v1/dossiers/{id}` | Xóa hồ sơ (chỉ khi `trang_thai = 'Đăng ký mới'`) | `dossier.delete` |
| `POST` | `/api/v1/dossiers/{id}/receive` | Xác nhận tiếp nhận (`Đăng ký mới` → `Chờ phân công`, set `ngay_tiep_nhan`) | `dossier.receive` |
| `PATCH` | `/api/v1/dossiers/{id}/combo` | Thiết lập Hình thức Combo & đồng bộ `cap_tbp` | `dossier.set_combo` |
| `POST` | `/api/v1/dossiers/{id}/products` | Thêm sản phẩm mới vào hồ sơ (cấp `stt` nguyên tử) | `dossier.create` / `dossier.edit_detail` |
| `PUT` | `/api/v1/dossiers/{id}/products/{productId}` | Cập nhật chi tiết sản phẩm + QCVN + Nhà máy/ISO + PT7 + KQĐK | `dossier.edit_detail` |
| `POST` | `/api/v1/dossiers/{id}/products/{productId}/copy` | Nhân bản sản phẩm sang danh sách ký hiệu mới | `dossier.edit_detail` |
| `DELETE` | `/api/v1/dossiers/{id}/products/{productId}` | Xóa sản phẩm trong hồ sơ (chỉ ở trạng thái cho phép) | `dossier.edit_detail` |
| `POST` | `/api/v1/dossiers/{id}/recalculate-codes` | Tính lại mã PPP, mã TL chuẩn cho các SP trong hồ sơ | `dossier.edit_detail` |

### 3.3. Quy trình Xử lý, Đánh giá, Lấy mẫu & Phê duyệt (`Workflow`)
| Method | Endpoint | Mô tả | Quyền |
|---|---|---|---|
| `GET` | `/api/v1/workflow/workload` | Thống kê tải công việc NXL / NTĐ phục vụ phân công | `dossier.assign` |
| `POST` | `/api/v1/dossiers/{id}/assign` | Giao xử lý (NXL, NTĐ, tính deadline chuẩn theo `tblletet`, gửi email) | `dossier.assign` |
| `POST` | `/api/v1/dossiers/{id}/deadline/request` | NXL đề nghị gia hạn deadline (`deadline_new`) | `deadline.request` |
| `POST` | `/api/v1/dossiers/{id}/deadline/decision` | LĐTT phê duyệt / từ chối gia hạn (reset `deadline_new` khi từ chối) | `deadline.approve` |
| `POST` | `/api/v1/dossiers/{id}/transfer/request` | Đề nghị luân chuyển miền (`Chờ luân chuyển`) | `transfer.request` |
| `POST` | `/api/v1/dossiers/{id}/transfer/decision` | LĐTT duyệt / từ chối / luân chuyển trực tiếp (đổi `ma_i`) | `transfer.approve` |
| `GET/PUT` | `/api/v1/dossiers/{id}/evaluation` | Xem / Cập nhật Đoàn đánh giá & xác nhận hoàn thành đánh giá | `evaluation.manage` |
| `GET/PUT` | `/api/v1/dossiers/{id}/sampling-pt7` | Khởi tạo / cập nhật bảng lấy mẫu PT7 (`tbllaymau2`) & đồng bộ serial mẫu | `sampling.manage` |
| `POST` | `/api/v1/dossiers/{id}/batches/submit-tdnb` | NXL gom SP tạo đợt (`batch_code`), tính phí dự thảo `/DT`, chuyển `Chờ thẩm định` | `batch.submit_tdnb` |
| `POST` | `/api/v1/batches/{batchId}/open` | Đánh dấu đã đọc (`is_read = 1`) & tự động chuyển `Chờ ...` → `Đang ...` | Theo vai trò nhận |
| `POST` | `/api/v1/batches/{batchId}/review-tdnb` | NTĐ trả kết quả (`Thẩm định nhất trí` / `Thẩm định chưa nhất trí`) | `batch.review_tdnb` |
| `POST` | `/api/v1/batches/{batchId}/submit-pdnb` | NXL chuyển `Chờ phê duyệt nội bộ` (chặn nếu chưa nhất trí hết) | `batch.submit_pdnb` |
| `POST` | `/api/v1/batches/{batchId}/revoke-pdnb` | NXL thu hồi gửi PDNB về `Đang xử lý` | `batch.revoke_pdnb` |
| `POST` | `/api/v1/batches/{batchId}/approve-pdnb` | LĐĐV chuyển `Chờ thẩm định tập trung` hoặc từ chối `Không phê duyệt` | `batch.approve_pdnb` |
| `POST` | `/api/v1/batches/{batchId}/revoke-tdtt` | LĐĐV thu hồi gửi TĐTT về `Chờ phê duyệt nội bộ` | `batch.revoke_tdtt` |
| `GET` | `/api/v1/approvals/tdtt-queue` | Danh sách đợt chờ / đang thẩm định tập trung | `batch.approve_tdtt` |
| `POST` | `/api/v1/batches/{batchId}/approve-tdtt` | TĐTT duyệt cấp số GCN & số TBP nguyên tử (`FOR UPDATE`) hoặc `Không nhất trí` | `batch.approve_tdtt` |
| `POST` | `/api/v1/batches/{batchId}/revoke-approval` | Thu hồi phê duyệt đã cấp số (tăng `so_lan_thu_hoi_pd += 1`) | `batch.revoke_approval` |
| `POST` | `/api/v1/batches/{batchId}/send-payment-notice` | Chuyển trạng thái `Chờ nộp phí` | `fee.send_payment_notice` |
| `POST` | `/api/v1/batches/{batchId}/deliver-certificate` | Xác nhận `Đã trả GCN` (kiểm tra đã nộp phí & có serial phôi) | `certificate.deliver` |
| `POST` | `/api/v1/dossiers/{id}/stop` / `/resume` | Dừng xử lý hồ sơ / Khôi phục hồ sơ dừng | `dossier.stop` / `.resume` |
| `GET/POST/PUT/DELETE` | `/api/v1/dossiers/{id}/comments` | Quản lý Ý kiến nội bộ (`type=0`) & Trao đổi DN (`type=1`) | `comment.*` |

### 3.4. Báo giá, Thông báo phí, Hóa đơn & Xuất Văn bản (`Billing` & `Documents`)
| Method | Endpoint | Mô tả | Quyền |
|---|---|---|---|
| `POST` | `/api/v1/dossiers/{id}/quote/preview` | Tính toán Báo giá tạm tính (dùng `FeeCalculatorService`) | `quote.export` |
| `GET` | `/api/v1/dossiers/{id}/quote/export` | Tải file Word Thông báo giá | `quote.export` |
| `GET` | `/api/v1/batches/{batchId}/fee-notice` | Chi tiết Thông báo phí & danh sách khoản phí | `fee.view` |
| `POST` | `/api/v1/batches/{batchId}/fee-notice/recalculate` | Tính lại toàn bộ khoản phí cho đợt TBP dự thảo | `fee.edit` |
| `PUT` | `/api/v1/batches/{batchId}/fee-notice` | Cập nhật dòng phí (tick/số lượng/đơn giá/thêm dòng thủ công/ghi chú TBP) | `fee.edit` |
| `GET` | `/api/v1/batches/{batchId}/fee-notice/export` | Tải file Word Thông báo nộp tiền | `fee.export` |
| `GET` | `/api/v1/invoices` | Danh sách TBP chờ thanh toán / đã xuất hóa đơn | `invoice.confirm_paid` |
| `POST` | `/api/v1/invoices/confirm-paid` | Cập nhật số hóa đơn, ngày hóa đơn, hình thức thanh toán (1 hoặc nhiều TBP) | `invoice.confirm_paid` |
| `GET` | `/api/v1/dossiers/{id}/exports/receipt` | Xuất Word Phiếu tiếp nhận (kèm QR) | `dossier.export_receipt` |
| `GET` | `/api/v1/dossiers/{id}/exports/evaluation/{docType}` | Xuất 5 loại phiếu Đoàn ĐG (`pdx`, `khdg`, `qdct`, `bblv`, `bcdg`) | `evaluation.manage` |
| `GET` | `/api/v1/dossiers/{id}/exports/sampling/{docType}` | Xuất BBLV / BCĐG lấy mẫu PT7 kèm phụ lục serial | `sampling.manage` |
| `GET` | `/api/v1/dossiers/{id}/exports/pdg` | Xuất Phiếu đánh giá hồ sơ (`pdghs.docx`) | `dossier.export_pdg` |
| `GET` | `/api/v1/dossiers/{id}/exports/dxpd` | Xuất Phiếu đề xuất ký duyệt (`pdxkd.docx`) | `dossier.export_pdg` |
| `GET` | `/api/v1/certificates/{productId}/export` | Xuất GCN `.docx` (hoặc `?format=preview` xem trước) tự chọn mẫu cũ/TT14-2026 | `certificate.export` |
| `GET` | `/api/v1/dossiers/{id}/certificates/export-zip` | Xuất toàn bộ GCN trong hồ sơ thành 1 file `.zip` | `certificate.export` |

### 3.5. Tra cứu, Báo cáo, Danh mục & Quản trị (`Search`, `Reports`, `Catalogs`, `Admin`)
| Method | Endpoint | Mô tả | Quyền |
|---|---|---|---|
| `GET` | `/api/v1/search/dossiers` & `/export-55` | Tra cứu hồ sơ nâng cao (lọc QCVN, HS Code, DN, ngày cấp) & xuất Excel 55 trường | `search.view`, `search.export_55` |
| `GET` | `/api/v1/reports/accounting/summary` | Tổng hợp doanh thu theo năm/trạng thái (không nhân bản dòng!) | `report.accounting` |
| `GET` | `/api/v1/reports/accounting/invoices-excel` | Xuất Excel Bảng kê hóa đơn bán ra theo tháng/năm | `report.accounting` |
| `GET` | `/api/v1/reports/accounting/fee-tracking-excel` | Xuất Excel Theo dõi thu phí năm | `report.accounting` |
| `GET` | `/api/v1/reports/overdue-gcn` | Thống kê hồ sơ chậm cấp GCN >7 ngày (đủ PT1/PT3/PT5/PT7) | `report.accounting` / `report.pending_gcn` |
| `POST` | `/api/v1/reports/pending-gcn/export` | Xuất Excel hồ sơ chưa cấp GCN (`ngay_cap_gcn IS NULL`) 3 sheet MB/MN/MT | `report.pending_gcn` |
| `GET` | `/api/v1/reports/export-pcn` | Xuất Excel danh sách tiếp nhận theo ngày sang PCN | `report.export_pcn` |
| `GET` | `/api/v1/reports/sequence-gaps` | Cảnh báo lủng số GCN & số TBP (`gap > 1`) | `report.sequence_gaps` |
| `CRUD + /approve` | `/api/v1/catalogs/enterprises` (`+ /dn2`, `/dn3`, `/request-code`, `/code`) | Quản lý Doanh nghiệp 3 cấp, duyệt DN, yêu cầu & cấp/xóa CODE | `catalog.dn.*`, `catalog.dn.issue_code` |
| `CRUD + /approve` | `/api/v1/catalogs/products`, `/qcvn`, `/iso-certificates`, `/manufacturers`, `/labs`, `/ttbs` | Quản lý toàn bộ danh mục hệ thống theo từng quyền riêng biệt | `catalog.*` |
| `GET/POST/DELETE` | `/api/v1/catalogs/serials` & `POST /assign` | Tạo dải serial phôi, gán phôi nguyên tử cho GCN | `catalog.serial.*` |
| `CRUD` | `/api/v1/admin/users`, `/rbac`, `/holidays`, `/settings`, `/audit-logs` | Quản trị cán bộ, phân quyền, ngày lễ, cấu hình hệ thống, nhật ký | `system.*` |
| `GET/POST` | `/api/v1/admin/sync/status` & `/reconcile` | Theo dõi trạng thái đồng bộ chạy song song `tblcnhq <-> cnhq_*` & đối soát dữ liệu | `SUPER_ADMIN` |

---

## 4. Lộ trình Triển khai chi tiết (6 Giai đoạn)

| Giai đoạn | Thời lượng dự kiến | Nội dung triển khai | Tiêu chí nghiệm thu (Exit Criteria) |
|---|---:|---|---|
| **Giai đoạn 0: Chốt thiết kế & Chuẩn bị DB** | 3–5 ngày | Duyệt `SCHEMA_NORMALIZATION.md`, `LOGIC_AUDIT.md`, `RBAC_MATRIX.md`. Tạo bộ bảng `cnhq_*` & `sys_*` trên MySQL (không chạm `tbl*`). Viết & chạy thử script ETL nạp dữ liệu mẫu + đối soát anomaly. | 100% dữ liệu từ `tblcnhq` ánh xạ sang `cnhq_*` khớp số lượng hồ sơ, sản phẩm, số GCN, tổng tiền TBP; app VB.NET cũ chạy hoàn toàn bình thường. |
| **Giai đoạn 1: Nền tảng Core, Auth & Danh mục** | 1.5–2 tuần | Dựng khung PHP 8.1 PDO (Router, Middleware, RBAC, CounterService `FOR UPDATE`, LegacySyncService) và khung Vue 3 (Vite, Pinia, Router, Tailwind, PrimeVue). Hoàn thiện Auth, User/RBAC, Cấu hình, Ngày lễ, và 7 module Danh mục + Cấp CODE + Serial phôi. | Test trên Shared Hosting chạy trơn tru; 100% API vượt qua test phân quyền (401/403) và chống SQLi. |
| **Giai đoạn 2: Tiếp nhận, Chi tiết Hồ sơ & Tra cứu** | 2 tuần | Xây dựng `DossierListView`, `DossierIntakeView` (gồm Import Excel), `DossierDetailView` (tab Thông tin chung, Sản phẩm + bảng con 1-N ISO/PT7/KQĐK/QCVN, Ý kiến, Combo, Copy SP), `DossierSearchView` (xuất 55 trường) và xuất Phiếu tiếp nhận. | Tạo/sửa hồ sơ trên Web đồng bộ 2 chiều sạch sang `tblcnhq`; VB.NET mở đọc/sửa lại không lỗi. |
| **Giai đoạn 3: Workflow Xử lý, Đánh giá, Lấy mẫu & Phê duyệt** | 2–2.5 tuần | Xây dựng toàn bộ State Machine: Giao xử lý (DeadlineService), Gia hạn, Luân chuyển, Đoàn đánh giá (5 phiếu Word), Lấy mẫu PT7, Chuyển TĐNB, Thẩm định NB, PDNB, TĐTT & Cấp số GCN/TBP nguyên tử, Thu hồi phê duyệt, Dừng/Khôi phục, Trả GCN. | Stress-test 10 request cấp số hồ sơ/GCN/TBP/phôi đồng thời: **0 trùng số, 0 lủng số**; lịch sử chuyển trạng thái đầy đủ 100%. |
| **Giai đoạn 4: Báo phí, Hóa đơn, Xuất GCN & Báo cáo** | 2 tuần | Xây dựng `FeeCalculatorService` dùng chung (Báo giá + TBP), `InvoiceManagementView`, `DocxTemplateService` cho mẫu GCN cũ & TT14/2026 (QR + dấu CR), Báo cáo kế toán (hết nhân bản doanh thu), Báo cáo HS chưa cấp GCN, Cảnh báo lủng số, Tiện ích Ghép/Tách PDF. | So sánh từng đồng tiền TBP, hóa đơn, file `.docx` GCN/TBP/PĐG xuất từ Web khớp 100% biểu mẫu pháp lý hiện hành. |
| **Giai đoạn 5: Chạy song song (UAT & Dual-Run)** | 2 tuần | Bật cron đồng bộ 2 chiều `tblcnhq <-> cnhq_*`. Cán bộ 3 miền chạy UAT thực tế song song với VB.NET; chạy công cụ đối soát số liệu cuối mỗi ngày. | 0 sai lệch giữa 2 hệ thống trong 7 ngày liên tiếp; 100% góp ý nghiệp vụ đã xử lý. |
| **Giai đoạn 6: Cắt chuyển chính thức (Cutover)** | 1–2 ngày | Khóa đăng nhập VB.NET → chạy đối soát lần cuối → chuyển service đồng bộ Portal đọc từ `cnhq_*` (hoặc View tương thích) → tắt Dual-Write → chuyển `tblcnhq` sang chế độ lưu trữ chỉ đọc (backup dài hạn). | Toàn bộ 3 miền vận hành 100% trên Web App; phương án Rollback sẵn sàng trong 15 phút nếu cần. |

---

## 5. Các Quyết định Nghiệp vụ & Kiến trúc ĐÃ CHỐT (Đã áp dụng)

| STT | Hạng mục | Quyết định đã chốt |
|---:|---|---|
| 1 | **Chạy song song & Cutover** | **BỎ hoàn toàn Dual-Write và Cron đồng bộ 2 chiều.** Chỉ dùng script ETL `cli/migrate_tblcnhq.php` (chạy theo lô 500 dòng, idempotent) để test trên bản sao dữ liệu và chạy lần cuối vào ngày cắt chuyển tắt hẳn WinForms. |
| 2 | **Ngày hết hạn GCN (`AUD-DATA-03`)** | PT1 & PT5: **Đã ngừng sử dụng**; PT3: **`+5 năm - 1 ngày`**; PT7: **`NULL`** (theo lô hàng, không fallback). |
| 3 | **Phí xem xét phương thức PT7** | Giữ mặc định theo `ModBaoPhi` (**`lot_count`** — số lượng lô hàng), lưu cấu hình trong `cnhq_settings.pt7_method_fee_mode` để dễ điều chỉnh. Hợp nhất Báo giá & TBP dùng chung `FeeCalculatorService` + TK ngân hàng MSB Hà Nội. |
| 4 | **Dừng xử lý & Thu hồi phê duyệt** | Khôi phục hồ sơ `Dừng xử lý`: **`LANH_DAO_DV` / `LANH_DAO_TT` / `SUPER_ADMIN`**. Thu hồi phê duyệt đã cấp số GCN/TBP: **`THAM_DINH_TT` / `LANH_DAO_TT` / `SUPER_ADMIN`** (bắt buộc nhập lý do & ghi lịch sử). |
| 5 | **Phạm vi dữ liệu `CHUYEN_VIEN_XL`** | Giữ mặc định **`OWN`** (chỉ xem hồ sơ mình xử lý/thẩm định, kể cả tra cứu & hồ sơ đã hoàn thành). |
| 6 | **Tài khoản & Mật khẩu** | Giữ nguyên thuật toán **MD5** tương thích `tblcanbo.password`; bổ sung kiểm tra `trangthai = 'Enable'`, khóa tạm brute-force và ép đổi mật khẩu mặc định. |
