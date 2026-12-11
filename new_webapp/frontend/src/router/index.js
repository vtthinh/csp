import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { usePortalAuthStore } from '@/stores/portalAuth'

const LoginView = () => import('@/views/LoginView.vue')
const MainLayout = () => import('@/layouts/MainLayout.vue')
const PortalLayout = () => import('@/layouts/PortalLayout.vue')
const PortalLoginView = () => import('@/views/portal/PortalLoginView.vue')
const PortalDashboardView = () => import('@/views/portal/PortalDashboardView.vue')
const PortalDossierFormView = () => import('@/views/portal/PortalDossierFormView.vue')
const DashboardView = () => import('@/views/DashboardView.vue')
const ForbiddenView = () => import('@/views/ForbiddenView.vue')
const ComingSoonView = () => import('@/views/ComingSoonView.vue')

// Giai đoạn 4: Hóa đơn, Báo cáo & Tiện ích PDF
const InvoiceManagementView = () => import('@/views/billing/InvoiceManagementView.vue')
const AccountingReportView = () => import('@/views/reports/AccountingReportView.vue')
const PendingGcnReportView = () => import('@/views/reports/PendingGcnReportView.vue')
const PdfToolView = () => import('@/views/tools/PdfToolView.vue')

// Giai đoạn 3: Thẩm định tập trung & Luân chuyển miền
const TdttApprovalQueueView = () => import('@/views/workflow/TdttApprovalQueueView.vue')
const TransferManagementView = () => import('@/views/workflow/TransferManagementView.vue')
const DelegationView = () => import('@/views/admin/DelegationView.vue')

// Giai đoạn 2: Hồ sơ, Tiếp nhận, Chi tiết 1-N & Tra cứu 55 trường
const DossierListView = () => import('@/views/dossiers/DossierListView.vue')
const DossierIntakeView = () => import('@/views/dossiers/DossierIntakeView.vue')
const DossierDetailView = () => import('@/views/dossiers/DossierDetailView.vue')
const DossierSearchView = () => import('@/views/dossiers/DossierSearchView.vue')

// Giai đoạn 1: Quản trị hệ thống
const UserManagementView = () => import('@/views/admin/UserManagementView.vue')
const RbacManagementView = () => import('@/views/admin/RbacManagementView.vue')
const SystemSettingsView = () => import('@/views/admin/SystemSettingsView.vue')
const HolidayListView = () => import('@/views/admin/HolidayListView.vue')
const AuditLogView = () => import('@/views/admin/AuditLogView.vue')
const CutoverToolsView = () => import('@/views/admin/CutoverToolsView.vue')
const FeedbackManagementView = () => import('@/views/admin/FeedbackManagementView.vue')

// Giai đoạn 1: 7 Danh mục Master Data
const EnterpriseCatalogView = () => import('@/views/catalogs/EnterpriseCatalogView.vue')
const ProductCatalogView = () => import('@/views/catalogs/ProductCatalogView.vue')
const QcvnCatalogView = () => import('@/views/catalogs/QcvnCatalogView.vue')
const IsoCatalogView = () => import('@/views/catalogs/IsoCatalogView.vue')
const ManufacturerCatalogView = () => import('@/views/catalogs/ManufacturerCatalogView.vue')
const LabCatalogView = () => import('@/views/catalogs/LabCatalogView.vue')
const SerialGcnView = () => import('@/views/catalogs/SerialGcnView.vue')

const routes = [
  {
    path: '/portal/login',
    name: 'portal-login',
    component: PortalLoginView,
    meta: { portalPublic: true, title: 'Cổng Khách hàng — Đăng nhập' },
  },
  {
    path: '/portal',
    component: PortalLayout,
    meta: { portalAuth: true },
    children: [
      {
        path: '',
        name: 'portal-home',
        component: PortalDashboardView,
        meta: { portalAuth: true, title: 'Cổng Khách hàng — Hồ sơ của tôi' },
      },
      {
        path: 'dossiers/new',
        name: 'portal-dossier-new',
        component: PortalDossierFormView,
        meta: { portalAuth: true, title: 'Nộp hồ sơ CNHQ trực tuyến' },
      },
      {
        path: 'dossiers/:id',
        name: 'portal-dossier-edit',
        component: PortalDossierFormView,
        meta: { portalAuth: true, title: 'Chi tiết hồ sơ trực tuyến' },
      },
    ],
  },
  {
    path: '/login',
    name: 'login',
    component: LoginView,
    meta: { public: true, title: 'Đăng nhập' },
  },
  {
    path: '/403',
    name: 'forbidden',
    component: ForbiddenView,
    meta: { requiresAuth: true, title: 'Không có quyền truy cập' },
  },
  {
    path: '/',
    component: MainLayout,
    meta: { requiresAuth: true },
    children: [
      {
        path: '',
        redirect: '/dossiers',
      },
      {
        path: 'dashboard',
        name: 'dashboard',
        component: DashboardView,
        meta: { title: 'Tổng quan điều hành' },
      },
      // ===== Giai đoạn 2 (Hoàn thiện): Hồ sơ & Tra cứu =====
      {
        path: 'dossiers',
        name: 'dossiers',
        component: DossierListView,
        meta: { title: 'Danh sách Hồ sơ CNHQ', permission: 'dossier.view' },
      },
      {
        path: 'dossiers/create',
        name: 'dossier-create',
        component: DossierIntakeView,
        meta: { title: 'Đăng ký mới Hồ sơ', permission: 'dossier.create' },
      },
      {
        path: 'dossiers/:id',
        name: 'dossier-detail',
        component: DossierDetailView,
        meta: { title: 'Chi tiết Hồ sơ CNHQ', permission: 'dossier.view' },
      },
      {
        path: 'search',
        name: 'search',
        component: DossierSearchView,
        meta: { title: 'Tra cứu Hồ sơ & Xuất 55 trường', permission: 'search.view' },
      },
      // ===== Giai đoạn 3 (Hoàn thiện): Phê duyệt TĐTT & Luân chuyển =====
      {
        path: 'approvals',
        name: 'approvals',
        component: TdttApprovalQueueView,
        meta: {
          title: 'Thẩm định tập trung & Cấp số GCN',
          anyPermissions: ['batch.approve_tdtt', 'batch.revoke_approval'],
        },
      },
      {
        path: 'transfers',
        name: 'transfers',
        component: TransferManagementView,
        meta: {
          title: 'Luân chuyển hồ sơ giữa các miền',
          anyPermissions: ['transfer.request', 'transfer.approve'],
        },
      },
      {
        path: 'delegations',
        name: 'delegations',
        component: DelegationView,
        meta: { title: 'Ủy quyền Phân công & Phê duyệt' },
      },
      // ===== Giai đoạn 4 (Hoàn thiện): Tài chính, Hóa đơn, Báo cáo, PDF =====
      {
        path: 'accounting/invoices',
        name: 'invoices',
        component: InvoiceManagementView,
        meta: { title: 'Hóa đơn & Xác nhận nộp phí', permission: 'invoice.confirm_paid' },
      },
      {
        path: 'reports/accounting',
        name: 'report-accounting',
        component: AccountingReportView,
        meta: { title: 'Báo cáo Kế toán & Doanh thu', permission: 'report.accounting' },
      },
      {
        path: 'reports/pending-gcn',
        name: 'report-pending-gcn',
        component: PendingGcnReportView,
        meta: {
          title: 'Báo cáo HS chưa cấp GCN & Lủng số',
          anyPermissions: ['report.pending_gcn', 'report.sequence_gaps'],
        },
      },
      {
        path: 'tools/pdf',
        name: 'tool-pdf',
        component: PdfToolView,
        meta: { title: 'Tiện ích Ghép / Tách PDF', permission: 'tool.pdf_merge_split' },
      },
      // ===== Giai đoạn 1 (Hoàn thiện): 7 Danh mục Master Data =====
      {
        path: 'catalogs/enterprises',
        name: 'catalog-enterprises',
        component: EnterpriseCatalogView,
        meta: { title: 'Danh mục Doanh nghiệp & Cấp CODE', permission: 'catalog.dn.view' },
      },
      {
        path: 'catalogs/products',
        name: 'catalog-products',
        component: ProductCatalogView,
        meta: { title: 'Danh mục Tên sản phẩm & Nhóm SP', permission: 'catalog.product.view' },
      },
      {
        path: 'catalogs/qcvn',
        name: 'catalog-qcvn',
        component: QcvnCatalogView,
        meta: { title: 'Danh mục QCVN & Biểu phí', permission: 'catalog.qcvn.view' },
      },
      {
        path: 'catalogs/iso-certificates',
        name: 'catalog-iso',
        component: IsoCatalogView,
        meta: { title: 'Danh mục Chứng chỉ ISO / Nhà máy', permission: 'catalog.iso.view' },
      },
      {
        path: 'catalogs/manufacturers',
        name: 'catalog-manufacturers',
        component: ManufacturerCatalogView,
        meta: { title: 'Danh mục Hãng sản xuất', permission: 'catalog.manufacturer.view' },
      },
      {
        path: 'catalogs/labs',
        name: 'catalog-labs',
        component: LabCatalogView,
        meta: { title: 'Danh mục Đơn vị đo kiểm', permission: 'catalog.lab.view' },
      },
      {
        path: 'catalogs/certificate-serials',
        name: 'catalog-serials',
        component: SerialGcnView,
        meta: { title: 'Quản lý Kho Serial phôi GCN', permission: 'catalog.serial.view' },
      },
      // ===== Giai đoạn 1 (Hoàn thiện): Quản trị Hệ thống =====
      {
        path: 'admin/users',
        name: 'admin-users',
        component: UserManagementView,
        meta: { title: 'Quản lý Cán bộ', permission: 'system.user.manage' },
      },
      {
        path: 'admin/rbac',
        name: 'admin-rbac',
        component: RbacManagementView,
        meta: { title: 'Ma trận Phân quyền RBAC', permission: 'system.rbac.manage' },
      },
      {
        path: 'admin/holidays',
        name: 'admin-holidays',
        component: HolidayListView,
        meta: { title: 'Quản lý Ngày nghỉ Lễ / Tết', permission: 'system.holiday.view' },
      },
      {
        path: 'admin/settings',
        name: 'admin-settings',
        component: SystemSettingsView,
        meta: { title: 'Cấu hình Hệ thống', permission: 'system.config.manage' },
      },
      {
        path: 'admin/audit-logs',
        name: 'admin-audit-logs',
        component: AuditLogView,
        meta: { title: 'Nhật ký Hệ thống (Audit Logs)', permission: 'system.audit_log.view' },
      },
      {
        path: 'admin/cutover',
        name: 'admin-cutover',
        component: CutoverToolsView,
        meta: { title: 'Đối soát dữ liệu & Mẫu Word', permission: 'system.config.manage' },
      },
      {
        path: 'admin/feedbacks',
        name: 'admin-feedbacks',
        component: FeedbackManagementView,
        meta: { title: 'Quản lý Góp ý & Báo lỗi', permission: 'system.feedback.manage' },
      },
    ],
  },
  {
    path: '/:pathMatch(.*)*',
    redirect: '/',
  },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

router.beforeEach(async (to) => {
  if (to.meta.title) {
    document.title = `${to.meta.title} — Hệ thống CNHQ`
  }

  // ===== Tách luồng Guard cho Cổng Khách hàng (/portal/*) =====
  if (to.meta.portalPublic || to.meta.portalAuth) {
    const portalAuth = usePortalAuthStore()
    if (!portalAuth.initialized) {
      await portalAuth.fetchMe()
    }
    if (to.meta.portalPublic) {
      if (to.name === 'portal-login' && portalAuth.isAuthenticated) {
        return { name: 'portal-home' }
      }
      return true
    }
    if (!portalAuth.isAuthenticated) {
      return {
        name: 'portal-login',
        query: to.fullPath && to.fullPath !== '/portal' ? { redirect: to.fullPath } : {},
      }
    }
    return true
  }

  const auth = useAuthStore()

  if (!auth.initialized) {
    await auth.fetchMe()
  }

  if (to.meta.public) {
    if (to.name === 'login' && auth.isAuthenticated) {
      return { name: 'dossiers' }
    }
    return true
  }

  if (to.meta.requiresAuth && !auth.isAuthenticated) {
    return {
      name: 'login',
      query: to.fullPath && to.fullPath !== '/' ? { redirect: to.fullPath } : {},
    }
  }

  if (to.meta.requiredRole && !(auth.roles || []).includes(to.meta.requiredRole)) {
    return { name: 'dossiers' }
  }

  if (to.meta.permission && !auth.can(to.meta.permission)) {
    return { name: 'forbidden', query: { from: to.fullPath, required: to.meta.permission } }
  }

  if (Array.isArray(to.meta.anyPermissions) && !auth.canAny(to.meta.anyPermissions)) {
    return { name: 'forbidden', query: { from: to.fullPath } }
  }

  return true
})

export default router
