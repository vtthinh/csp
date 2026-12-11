<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'
import Popover from 'primevue/popover'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import { useNotificationStore } from '@/stores/notifications'
import { usePermission } from '@/composables/usePermission'
import ChangePasswordDialog from '@/components/ChangePasswordDialog.vue'
import TwoFactorDialog from '@/components/TwoFactorDialog.vue'
import FeedbackDialog from '@/components/FeedbackDialog.vue'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const notifStore = useNotificationStore()
const toast = useToast()
const { can, canAny } = usePermission()

const sidebarOpen = ref(true)
const mobileOpen = ref(false)
const showChangePass = ref(false)
const show2faDialog = ref(false)
const showFeedbackDialog = ref(false)
const feedbackNewCount = ref(0)
const notifPopoverRef = ref(null)
let notifPollTimer = null

async function loadFeedbackBadge() {
  if (!can('system.feedback.manage')) {
    feedbackNewCount.value = 0
    return
  }
  try {
    const res = await http.get('/admin/feedbacks/summary', { silent: true })
    feedbackNewCount.value = Number(res?.new_count || 0)
  } catch {
  }
}

function handleNewNotifications(newItems) {
  let shouldRefreshAuth = false
  for (const n of newItems) {
    const evt = String(n.event_type || '')
    if (evt.startsWith('DELEGATION_')) {
      shouldRefreshAuth = true
    }
    if (evt === 'FEEDBACK_SUBMITTED') {
      loadFeedbackBadge()
    }
    const isWarn = evt.includes('REJECT') || evt.includes('STOP') || evt.includes('REVOKED') || evt.includes('EXPIRED')
    toast.add({
      group: 'notif',
      severity: isWarn ? 'warn' : 'info',
      summary: n.title || 'Thông báo mới',
      detail: n.message || '',
      life: 6500,
    })
  }
  if (shouldRefreshAuth) {
    auth.fetchMe()
  }
}

const activeDelegationsReceived = computed(() => auth.user?.active_delegations_received || [])

async function quickReturnDelegation(dlg) {
  try {
    const res = await http.post(`/delegations/${dlg.id}/return`, {})
    toast.add({ severity: 'success', summary: 'Đã trả lại quyền', detail: res.message, life: 4000 })
    await auth.fetchMe()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể trả lại quyền', detail: err.message, life: 4500 })
  }
}

function toggleNotifPopover(event) {
  notifPopoverRef.value?.toggle(event)
  notifStore.fetchNotifications({ silent: false })
}

async function openNotification(item) {
  notifPopoverRef.value?.hide()
  if (!item.is_read) {
    await notifStore.markRead(item.id)
  }
  if (item.event_type === 'FEEDBACK_UPDATED') {
    showFeedbackDialog.value = true
    return
  }
  if (item.link_url) {
    router.push(item.link_url)
  }
}

function menuBadgeCount(item) {
  if (item.to === '/dossiers') return notifStore.unreadByCategory.dossier || 0
  if (item.to === '/approvals') return notifStore.unreadByCategory.approval || 0
  if (item.to === '/transfers') return notifStore.unreadByCategory.transfer || 0
  if (item.to === '/admin/feedbacks') return feedbackNewCount.value || 0
  return 0
}

// Tự động phát hiện không thao tác 10 phút -> hiện đếm ngược 30 giây -> tự động đăng xuất
const IDLE_LIMIT_MS = 10 * 60 * 1000
const COUNTDOWN_SECONDS = 30
const idleWarningVisible = ref(false)
const idleCountdown = ref(COUNTDOWN_SECONDS)
const keepingAlive = ref(false)
let lastActivityAt = Date.now()
let idleCheckInterval = null
let countdownInterval = null

function recordUserActivity() {
  if (idleWarningVisible.value) return
  lastActivityAt = Date.now()
}

function stopCountdown() {
  if (countdownInterval) {
    clearInterval(countdownInterval)
    countdownInterval = null
  }
}

async function forceIdleLogout() {
  stopCountdown()
  idleWarningVisible.value = false
  await auth.logout()
  toast.add({
    severity: 'warn',
    summary: 'Đã tự động đăng xuất',
    detail: 'Phiên làm việc đã hết hạn do không có thao tác trong 10 phút.',
    life: 5000,
  })
  await router.replace({ name: 'login' })
}

function startIdleCountdown() {
  if (idleWarningVisible.value) return
  idleWarningVisible.value = true
  idleCountdown.value = COUNTDOWN_SECONDS
  stopCountdown()
  countdownInterval = setInterval(() => {
    idleCountdown.value -= 1
    if (idleCountdown.value <= 0) {
      forceIdleLogout()
    }
  }, 1000)
}

async function stayLoggedIn() {
  keepingAlive.value = true
  try {
    await http.post('/auth/keep-alive', {})
    stopCountdown()
    idleWarningVisible.value = false
    lastActivityAt = Date.now()
    toast.add({ severity: 'success', summary: 'Đã duy trì đăng nhập', detail: 'Phiên làm việc được gia hạn thêm 10 phút.', life: 2500 })
  } catch {
    await forceIdleLogout()
  } finally {
    keepingAlive.value = false
  }
}

const activityEvents = ['mousemove', 'mousedown', 'keydown', 'scroll', 'touchstart', 'click']

onMounted(() => {
  lastActivityAt = Date.now()
  activityEvents.forEach((ev) => window.addEventListener(ev, recordUserActivity, { passive: true }))
  idleCheckInterval = setInterval(() => {
    if (!auth.isAuthenticated || idleWarningVisible.value) return
    if (Date.now() - lastActivityAt >= IDLE_LIMIT_MS) {
      startIdleCountdown()
    }
  }, 1000)

  if (auth.isAuthenticated) {
    notifStore.fetchNotifications({ silent: true })
    loadFeedbackBadge()
  }
  notifPollTimer = setInterval(() => {
    if (!auth.isAuthenticated) return
    notifStore.fetchNotifications({ silent: true, onNewItems: handleNewNotifications })
    if (can('system.feedback.manage')) {
      loadFeedbackBadge()
    }
  }, 12000)
})

onBeforeUnmount(() => {
  activityEvents.forEach((ev) => window.removeEventListener(ev, recordUserActivity))
  if (idleCheckInterval) clearInterval(idleCheckInterval)
  if (notifPollTimer) clearInterval(notifPollTimer)
  stopCountdown()
})

// Tự động mở hộp thoại bắt buộc đổi mật khẩu nếu đang dùng mật khẩu mặc định
// Nếu đã đổi mật khẩu rồi nhưng vai trò bắt buộc 2FA -> mở hộp thoại cài Google Authenticator
watch(
  () => [auth.mustChangePassword, auth.mustSetup2fa],
  ([mustPass, must2fa]) => {
    if (mustPass) {
      showChangePass.value = true
    } else if (must2fa) {
      show2faDialog.value = true
    }
  },
  { immediate: true }
)

const REGION_LABEL = {
  MB: 'Miền Bắc (A)',
  MN: 'Miền Nam (B)',
  MT: 'Miền Trung (C)',
}

const SCOPE_LABEL = {
  ALL: 'Toàn quốc',
  MULTI_REGION: 'Liên miền',
  REGION: 'Theo miền',
  OWN: 'Hồ sơ phụ trách',
}

const rawMenuGroups = [
  {
    label: 'NGHIỆP VỤ HỒ SƠ',
    items: [
      { label: 'Danh sách Hồ sơ CNHQ', icon: 'pi pi-folder-open', to: '/dossiers', permission: 'dossier.view' },
      { label: 'Tổng quan', icon: 'pi pi-home', to: '/dashboard' },
      { label: 'Đăng ký mới Hồ sơ', icon: 'pi pi-plus-circle', to: '/dossiers/create', permission: 'dossier.create' },
      { label: 'Tra cứu & Xuất 55 trường', icon: 'pi pi-search', to: '/search', permission: 'search.view' },
    ],
  },
  {
    label: 'PHÊ DUYỆT & TÀI CHÍNH',
    items: [
      { label: 'Thẩm định tập trung', icon: 'pi pi-verified', to: '/approvals', permission: 'batch.approve_tdtt' },
      {
        label: 'Luân chuyển hồ sơ',
        icon: 'pi pi-arrows-h',
        to: '/transfers',
        anyPermissions: ['transfer.request', 'transfer.approve'],
      },
      { label: 'Hóa đơn & Nộp phí', icon: 'pi pi-receipt', to: '/accounting/invoices', permission: 'invoice.confirm_paid' },
      { label: 'Ủy quyền tạm thời', icon: 'pi pi-user-edit', to: '/delegations', showWhen: 'delegation' },
    ],
  },
  {
    label: 'BÁO CÁO & TIỆN ÍCH',
    items: [
      { label: 'Báo cáo Kế toán', icon: 'pi pi-chart-bar', to: '/reports/accounting', permission: 'report.accounting' },
      { label: 'HS chưa cấp GCN / Lủng số', icon: 'pi pi-exclamation-triangle', to: '/reports/pending-gcn', permission: 'report.pending_gcn' },
      { label: 'Ghép / Tách PDF', icon: 'pi pi-file-pdf', to: '/tools/pdf', permission: 'tool.pdf_merge_split' },
    ],
  },
  {
    label: 'DANH MỤC HỆ THỐNG',
    items: [
      { label: 'Doanh nghiệp & CODE', icon: 'pi pi-building', to: '/catalogs/enterprises', permission: 'catalog.dn.view' },
      { label: 'Tên sản phẩm', icon: 'pi pi-box', to: '/catalogs/products', permission: 'catalog.product.view' },
      { label: 'Quy chuẩn (QCVN)', icon: 'pi pi-book', to: '/catalogs/qcvn', permission: 'catalog.qcvn.view' },
      { label: 'Chứng chỉ ISO / Nhà máy', icon: 'pi pi-shield', to: '/catalogs/iso-certificates', permission: 'catalog.iso.view' },
      { label: 'Hãng sản xuất', icon: 'pi pi-globe', to: '/catalogs/manufacturers', permission: 'catalog.manufacturer.view' },
      { label: 'Đơn vị đo kiểm', icon: 'pi pi-sliders-h', to: '/catalogs/labs', permission: 'catalog.lab.view' },
      { label: 'Kho Serial phôi GCN', icon: 'pi pi-barcode', to: '/catalogs/certificate-serials', permission: 'catalog.serial.view' },
    ],
  },
  {
    label: 'QUẢN TRỊ HỆ THỐNG',
    items: [
      { label: 'Quản lý Cán bộ', icon: 'pi pi-users', to: '/admin/users', permission: 'system.user.manage' },
      { label: 'Phân quyền RBAC', icon: 'pi pi-key', to: '/admin/rbac', permission: 'system.rbac.manage' },
      { label: 'Ngày nghỉ Lễ / Tết', icon: 'pi pi-calendar', to: '/admin/holidays', permission: 'system.holiday.view' },
      { label: 'Cấu hình hệ thống', icon: 'pi pi-cog', to: '/admin/settings', permission: 'system.config.manage' },
      { label: 'Đối soát & Mẫu Word', icon: 'pi pi-file-check', to: '/admin/cutover', permission: 'system.config.manage' },
      { label: 'Góp ý & Báo lỗi', icon: 'pi pi-flag', to: '/admin/feedbacks', permission: 'system.feedback.manage' },
      { label: 'Nhật ký hệ thống', icon: 'pi pi-history', to: '/admin/audit-logs', permission: 'system.audit_log.view' },
    ],
  },
]

const visibleMenuGroups = computed(() =>
  rawMenuGroups
    .map((group) => ({
      ...group,
      items: group.items.filter((item) => {
        if (item.showWhen === 'delegation') {
          return Boolean(auth.user?.can_delegate) || (auth.user?.active_delegations_received?.length || 0) > 0
        }
        if (item.requiredRole && !(auth.roles || []).includes(item.requiredRole)) return false
        if (item.permission) return can(item.permission)
        if (item.anyPermissions) return canAny(item.anyPermissions)
        return true
      }),
    }))
    .filter((group) => group.items.length > 0)
)

function isActive(path) {
  if (path === '/') return route.path === '/'
  return route.path === path || route.path.startsWith(`${path}/`)
}

function navigate(path) {
  mobileOpen.value = false
  router.push(path)
}

async function handleLogout() {
  notifStore.reset()
  await auth.logout()
  toast.add({
    severity: 'info',
    summary: 'Đã đăng xuất',
    detail: 'Phiên làm việc đã được đóng an toàn.',
    life: 2500,
  })
  router.replace({ name: 'login' })
}
</script>

<template>
  <div class="min-h-screen flex bg-slate-50">
    <!-- Mobile backdrop -->
    <div
      v-if="mobileOpen"
      class="fixed inset-0 z-30 bg-slate-900/40 lg:hidden"
      @click="mobileOpen = false"
    />

    <!-- Sidebar -->
    <aside
      :class="[
        'fixed lg:sticky top-0 left-0 z-40 h-screen bg-slate-900 text-slate-100 flex flex-col transition-all duration-200 border-r border-slate-800 shrink-0',
        sidebarOpen ? 'w-68' : 'w-20',
        mobileOpen ? 'translate-x-0' : '-translate-x-full lg:translate-x-0',
      ]"
    >
      <!-- Brand header -->
      <div class="h-16 px-4 flex items-center justify-between border-b border-slate-800">
        <div class="flex items-center gap-3 min-w-0">
          <div class="w-9 h-9 rounded-lg bg-blue-600 flex items-center justify-center font-bold text-white shrink-0 shadow-sm">
            CQ
          </div>
          <div v-if="sidebarOpen" class="truncate">
            <div class="text-sm font-semibold tracking-wide text-white truncate">TQC — CNHQ</div>
            <div class="text-[11px] text-slate-400 truncate">Chứng nhận Hợp quy</div>
          </div>
        </div>
        <button
          type="button"
          class="hidden lg:inline-flex p-1.5 rounded-md text-slate-400 hover:text-white hover:bg-slate-800"
          :title="sidebarOpen ? 'Thu gọn menu' : 'Mở rộng menu'"
          @click="sidebarOpen = !sidebarOpen"
        >
          <i :class="sidebarOpen ? 'pi pi-angle-double-left' : 'pi pi-angle-double-right'" />
        </button>
      </div>

      <!-- Dynamic RBAC Menu -->
      <nav class="flex-1 overflow-y-auto cnhq-scrollbar py-3 px-2.5 space-y-5">
        <div v-for="group in visibleMenuGroups" :key="group.label">
          <div
            v-if="sidebarOpen"
            class="px-2.5 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-slate-400"
          >
            {{ group.label }}
          </div>
          <ul class="space-y-0.5">
            <li v-for="item in group.items" :key="item.to">
              <button
                type="button"
                :title="item.label"
                :class="[
                  'w-full flex items-center gap-3 px-2.5 py-2 rounded-lg text-sm transition-colors text-left',
                  isActive(item.to)
                    ? 'bg-blue-600 text-white font-medium shadow-sm'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white',
                ]"
                @click="navigate(item.to)"
              >
                <i :class="[item.icon, 'text-base shrink-0']" />
                <span v-if="sidebarOpen" class="truncate flex-1">{{ item.label }}</span>
                <span
                  v-if="menuBadgeCount(item) > 0"
                  class="inline-flex items-center justify-center min-w-[20px] h-5 px-1.5 rounded-full bg-red-600 text-white text-[11px] font-semibold leading-none shrink-0"
                >
                  {{ menuBadgeCount(item) > 99 ? '99+' : menuBadgeCount(item) }}
                </span>
              </button>
            </li>
          </ul>
        </div>
      </nav>

      <!-- Scope footer -->
      <div v-if="sidebarOpen" class="p-3 border-t border-slate-800 text-xs text-slate-400 bg-slate-950/40">
        <div class="flex items-center justify-between">
          <span>Phạm vi dữ liệu:</span>
          <span class="font-semibold text-blue-300">{{ SCOPE_LABEL[auth.dataScope] || auth.dataScope }}</span>
        </div>
        <div class="flex items-center justify-between mt-1">
          <span>Vùng quản lý:</span>
          <span class="font-mono text-slate-200">{{ auth.allowedRegions.join(', ') }}</span>
        </div>
      </div>
    </aside>

    <!-- Main Area -->
    <div class="flex-1 flex flex-col min-w-0">
      <!-- Topbar -->
      <header class="h-14 sticky top-0 z-20 bg-white border-b border-slate-200 px-4 lg:px-6 flex items-center justify-between gap-4">
        <div class="flex items-center gap-3 min-w-0">
          <button
            type="button"
            class="lg:hidden p-2 rounded-lg text-slate-600 hover:bg-slate-100"
            @click="mobileOpen = true"
          >
            <i class="pi pi-bars text-base" />
          </button>
          <h1 class="text-[15px] font-semibold text-slate-800 truncate">
            {{ route.meta.title || 'Hệ thống CNHQ' }}
          </h1>
        </div>

        <div class="flex items-center gap-2.5 shrink-0">
          <div class="hidden md:flex items-center gap-2 text-[13px] whitespace-nowrap">
            <span class="text-slate-800">{{ auth.user?.hoten }}</span>
            <span class="text-slate-300">·</span>
            <span class="text-slate-500 max-w-[220px] truncate" :title="auth.user?.phongban || auth.user?.email">
              {{ auth.user?.phongban || auth.user?.email }}
            </span>
            <Tag
              :value="REGION_LABEL[auth.user?.mien] || auth.user?.mien"
              severity="info"
              class="!py-0.5 !px-2"
            />
          </div>

          <Button
            icon="pi pi-flag"
            label="Báo lỗi / Góp ý"
            severity="warn"
            outlined
            size="small"
            class="hidden sm:inline-flex"
            title="Gửi góp ý hoặc báo lỗi hệ thống cho Quản trị viên"
            @click="showFeedbackDialog = true"
          />
          <Button
            icon="pi pi-flag"
            severity="warn"
            text
            rounded
            class="sm:hidden"
            title="Gửi góp ý hoặc báo lỗi cho Quản trị viên"
            @click="showFeedbackDialog = true"
          />

          <button
            type="button"
            class="relative inline-flex items-center justify-center w-9 h-9 rounded-full text-slate-600 hover:bg-slate-100 transition cursor-pointer"
            title="Thông báo hệ thống"
            @click="toggleNotifPopover"
          >
            <i class="pi pi-bell text-base" />
            <span
              v-if="notifStore.unreadCount > 0"
              class="absolute -top-0.5 -right-0.5 inline-flex items-center justify-center min-w-[18px] h-[18px] px-1 rounded-full bg-red-600 text-white text-[10px] font-semibold leading-none shadow"
            >
              {{ notifStore.unreadCount > 99 ? '99+' : notifStore.unreadCount }}
            </span>
          </button>

          <Popover ref="notifPopoverRef" class="w-96 max-w-[92vw]">
            <div class="space-y-2">
              <div class="flex items-center justify-between pb-2 border-b border-slate-200">
                <div class="flex items-center gap-2">
                  <span class="font-semibold text-slate-800">Thông báo</span>
                  <span
                    v-if="notifStore.unreadCount > 0"
                    class="px-1.5 py-0.5 rounded-full bg-red-600 text-white text-[11px] font-semibold leading-none"
                  >
                    {{ notifStore.unreadCount }}
                  </span>
                </div>
                <Button
                  v-if="notifStore.unreadCount > 0"
                  label="Đánh dấu đã đọc hết"
                  text
                  size="small"
                  class="!py-0.5 !px-1.5"
                  @click="notifStore.markAllRead()"
                />
              </div>

              <div v-if="notifStore.items.length === 0" class="py-6 text-center text-slate-500">
                Chưa có thông báo nào.
              </div>
              <div v-else class="max-h-96 overflow-y-auto divide-y divide-slate-100">
                <button
                  v-for="n in notifStore.items"
                  :key="n.id"
                  type="button"
                  class="w-full text-left px-2 py-2.5 hover:bg-slate-50 transition flex items-start gap-2.5 cursor-pointer"
                  :class="n.is_read ? 'opacity-75' : 'bg-blue-50/50'"
                  @click="openNotification(n)"
                >
                  <span
                    class="w-2 h-2 rounded-full mt-1.5 shrink-0"
                    :class="n.is_read ? 'bg-slate-300' : 'bg-red-600'"
                  />
                  <div class="min-w-0 flex-1">
                    <div class="text-slate-800 truncate" :class="n.is_read ? '' : 'font-semibold'">
                      {{ n.title }}
                    </div>
                    <div class="text-slate-600 text-[12px] mt-0.5 line-clamp-2">{{ n.message }}</div>
                    <div class="text-[11px] text-slate-400 mt-1">{{ n.created_at }}</div>
                  </div>
                </button>
              </div>
            </div>
          </Popover>

          <Button
            icon="pi pi-shield"
            :severity="auth.totpEnabled ? 'success' : 'secondary'"
            text
            rounded
            :title="auth.totpEnabled ? 'Xác thực 2 bước (2FA đang BẬT)' : 'Cài đặt Google Authenticator (2FA)'"
            @click="show2faDialog = true"
          />
          <Button
            icon="pi pi-key"
            severity="secondary"
            text
            rounded
            title="Đổi mật khẩu"
            @click="showChangePass = true"
          />
          <Button
            icon="pi pi-sign-out"
            severity="danger"
            text
            rounded
            title="Đăng xuất"
            @click="handleLogout"
          />
        </div>
      </header>

      <!-- Page Content -->
      <main class="flex-1 p-4 lg:p-6">
        <div
          v-if="activeDelegationsReceived.length > 0"
          class="mb-4 rounded-lg border border-amber-300 bg-amber-50 px-3.5 py-2.5 flex flex-wrap items-center justify-between gap-2 text-amber-900"
        >
          <div class="space-y-1">
            <div v-for="dlg in activeDelegationsReceived" :key="dlg.id" class="flex flex-wrap items-center gap-2">
              <i class="pi pi-user-edit text-amber-700" />
              <span>
                Đang nhận ủy quyền từ <strong>{{ dlg.grantor_name }}</strong>
                ({{ (dlg.scope_keys || []).join(', ') }}) đến {{ dlg.expires_at }} — {{ dlg.reason }}
              </span>
              <Button
                label="Trả lại quyền"
                icon="pi pi-undo"
                severity="warn"
                size="small"
                @click="quickReturnDelegation(dlg)"
              />
            </div>
          </div>
          <Button label="Quản lý ủy quyền" text size="small" @click="router.push('/delegations')" />
        </div>
        <RouterView />
      </main>
    </div>

    <!-- Modal Đổi mật khẩu -->
    <ChangePasswordDialog
      v-model:visible="showChangePass"
      :forced="auth.mustChangePassword"
    />

    <!-- Modal Google Authenticator (2FA) -->
    <TwoFactorDialog
      v-model:visible="show2faDialog"
      :forced="!auth.mustChangePassword && auth.mustSetup2fa"
    />

    <!-- Modal Góp ý & Báo lỗi gửi ADMIN -->
    <FeedbackDialog
      v-model:visible="showFeedbackDialog"
      mode="staff"
      @submitted="loadFeedbackBadge"
    />

    <!-- Modal cảnh báo hết phiên sau 10 phút không thao tác (đếm ngược 30 giây) -->
    <Dialog
      v-model:visible="idleWarningVisible"
      modal
      :closable="false"
      :close-on-escape="false"
      header="Cảnh báo hết phiên làm việc"
      class="w-full max-w-md mx-4"
    >
      <div class="space-y-3 pt-1">
        <Message severity="warn" :closable="false">
          Bạn đã không thao tác trong 10 phút. Hệ thống sẽ tự động đăng xuất sau
          <strong class="text-rose-700">{{ idleCountdown }} giây</strong> nữa để bảo vệ tài khoản.
        </Message>
      </div>
      <template #footer>
        <Button label="Đăng xuất ngay" severity="secondary" text size="small" @click="forceIdleLogout" />
        <Button
          label="Duy trì đăng nhập"
          icon="pi pi-refresh"
          size="small"
          :loading="keepingAlive"
          @click="stayLoggedIn"
        />
      </template>
    </Dialog>
  </div>
</template>
