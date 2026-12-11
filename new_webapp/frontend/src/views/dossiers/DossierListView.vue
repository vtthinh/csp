<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Message from 'primevue/message'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import Menu from 'primevue/menu'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import { usePermission } from '@/composables/usePermission'

const router = useRouter()
const route = useRoute()
const toast = useToast()
const confirm = useConfirm()
const auth = useAuthStore()
const { can, canAny } = usePermission()

const loading = ref(false)
const items = ref([])
const totalRecords = ref(0)
const statusSummary = ref({ total_all: 0, by_status: [] })
const exportingId = ref(null)

const filters = reactive({
  q: '',
  trang_thai: '',
  ma_i: '',
  pt: '',
  overdue_only: false,
  due_soon: false,
  date_from: '',
  date_to: '',
  assigned: '',
  show_completed: true,
  page: 1,
  per_page: 25,
})

// Áp dụng bộ lọc được truyền từ Dashboard (query string)
function applyRouteQuery() {
  const q = route.query || {}
  if (typeof q.trang_thai === 'string') filters.trang_thai = q.trang_thai
  if (typeof q.ma_i === 'string') filters.ma_i = q.ma_i
  if (typeof q.pt === 'string') filters.pt = q.pt
  if (typeof q.date_from === 'string') filters.date_from = q.date_from
  if (typeof q.date_to === 'string') filters.date_to = q.date_to
  if (typeof q.assigned === 'string') filters.assigned = q.assigned
  if (q.show_completed === '0') filters.show_completed = false
  if (q.overdue_only === '1' || q.overdue_only === 'true') filters.overdue_only = true
  if (q.due_soon === '1' || q.due_soon === 'true') filters.due_soon = true
}

const hasDashboardFilter = () =>
  filters.due_soon || filters.date_from !== '' || filters.date_to !== '' || filters.assigned !== '' || filters.trang_thai.includes(',')

const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
  { label: 'Khác (Q)', value: 'Q' },
]

const ptOptions = [
  { label: 'Tất cả PT', value: '' },
  { label: 'Phương thức 3', value: '3' },
  { label: 'Phương thức 7', value: '7' },
]

const comboOptions = [
  { label: 'Không Combo', value: 'Không Combo' },
  { label: 'Combo 1 phần', value: 'Combo 1 phần' },
  { label: 'Combo toàn phần', value: 'Combo toàn phần' },
]

// Combo dialog
const comboDialog = ref(false)
const comboSaving = ref(false)
const comboTarget = ref(null)
const comboForm = reactive({
  hinhthuc_combo: 'Không Combo',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
})

// Receive dialog (cho phép NTN nhập luôn thông tin Combo tùy chọn khi tiếp nhận)
const receiveDialog = ref(false)
const receiveSaving = ref(false)
const receiveTarget = ref(null)
const receiveForm = reactive({
  hinhthuc_combo: 'Không Combo',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
})

// Dừng xử lý & Tiếp tục xử lý (2 bước phê duyệt)
const stopReqDialog = ref(false)
const stopDecDialog = ref(false)
const resumeReqDialog = ref(false)
const resumeDecDialog = ref(false)
const stopSaving = ref(false)
const stopTarget = ref(null)
const stopReason = ref('')

// Trả lại hồ sơ Online cho KH bổ sung
const returnOnlineDialog = ref(false)
const returnOnlineSaving = ref(false)
const returnOnlineTarget = ref(null)
const returnOnlineReason = ref('')

// Popup Menu 3 chấm dọc
const actionMenuRef = ref(null)
const activeRow = ref(null)
const actionMenuItems = ref([])

// QR Modal (Phiếu tiếp nhận / Giấy chứng nhận)
const qrDialog = ref(false)
const qrLoading = ref(false)
const qrData = ref(null)

const ALLOWED_STOP_STATUSES = ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí']
const ALLOWED_COMBO_STATUSES = [
  'Đăng ký mới',
  'KH đăng ký mới',
  'Chờ bổ sung hồ sơ',
  'Chờ phân công',
  'Chờ xử lý',
  'Đang xử lý',
  'Thẩm định chưa nhất trí',
  'Thẩm định không nhất trí',
]
const TERMINAL_STATUSES = ['Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'HS cũ', 'Kết thúc xử lý', 'Hủy']

function getRowStatuses(row) {
  return String(row.trang_thai_summary || '')
    .split('|')
    .map((s) => s.trim())
    .filter(Boolean)
}

function canStopRow(row) {
  const sts = getRowStatuses(row)
  return sts.length > 0 && sts.every((s) => ALLOWED_STOP_STATUSES.includes(s))
}

function canComboRow(row) {
  const sts = getRowStatuses(row)
  if (sts.length === 0) return false
  if ((auth.user?.roles || []).includes('SUPER_ADMIN')) {
    return sts.every((s) => !TERMINAL_STATUSES.includes(s))
  }
  return sts.every((s) => ALLOWED_COMBO_STATUSES.includes(s))
}

function canApproveStopResume() {
  return Boolean(auth.user?.can_approve_stop_resume)
}

function buildMenuItems(row) {
  const isNew = isOnlyNewRegistration(row)
  const isOnlineNew = Boolean(row.is_online_submission) && getRowStatuses(row).every((s) => s === 'KH đăng ký mới')
  const hasOfficialGcn = Number(row.official_gcn_count || 0) > 0
  const sts = getRowStatuses(row)
  const eligibleStop = canStopRow(row)
  const eligibleCombo = canComboRow(row)
  const canComboPerm = canAny(['dossier.set_combo', 'dossier.receive', 'dossier.create'])
  const isWaitingStop = sts.includes('Chờ phê duyệt dừng xử lý')
  const isStopped = sts.includes('Dừng xử lý')
  const isWaitingResume = sts.includes('Chờ phê duyệt tiếp tục xử lý')
  const canRequestStopResume = can('dossier.stop') || can('dossier.resume') || can('dossier.edit_detail')
  const approverOk = canApproveStopResume()

  return [
    {
      label: 'Hồ sơ & Tiếp nhận',
      items: [
        {
          label: 'Mở chi tiết & xử lý hồ sơ',
          icon: 'pi pi-folder-open',
          disabled: !can('dossier.view'),
          command: () => openDetail(row),
        },
        {
          label: 'Tiếp nhận chính thức (→ Chờ phân công)',
          icon: 'pi pi-check-circle',
          disabled: !can('dossier.receive') || !isNew,
          command: () => confirmReceive(row),
        },
        {
          label: 'Trả lại KH bổ sung hồ sơ (Email)',
          icon: 'pi pi-reply',
          disabled: !can('dossier.receive') || !isOnlineNew,
          command: () => openReturnOnlineDialog(row),
        },
        {
          label: 'Thay đổi hình thức Combo',
          icon: 'pi pi-sliders-h',
          disabled: !canComboPerm || !eligibleCombo,
          command: () => openComboDialog(row),
        },
        {
          label: 'Dừng xử lý hồ sơ',
          icon: 'pi pi-pause-circle',
          disabled: !canRequestStopResume || !eligibleStop,
          command: () => openStopReqDialog(row),
        },
        {
          label: 'Phê duyệt / Từ chối dừng xử lý',
          icon: 'pi pi-check-square',
          disabled: !approverOk || !isWaitingStop,
          command: () => openStopDecDialog(row),
        },
        {
          label: 'Đề nghị tiếp tục xử lý',
          icon: 'pi pi-play-circle',
          disabled: !canRequestStopResume || !isStopped,
          command: () => openResumeReqDialog(row),
        },
        {
          label: 'Phê duyệt / Từ chối tiếp tục xử lý',
          icon: 'pi pi-verified',
          disabled: !approverOk || !isWaitingResume,
          command: () => openResumeDecDialog(row),
        },
        {
          label: 'Xuất Phiếu tiếp nhận (.docx)',
          icon: 'pi pi-file-word',
          disabled: !can('dossier.export_receipt'),
          command: () => exportReceipt(row),
        },
        {
          label: 'Xóa hồ sơ (Đăng ký mới)',
          icon: 'pi pi-trash',
          disabled: !can('dossier.delete') || !isNew,
          command: () => confirmDelete(row),
        },
      ],
    },
    { separator: true },
    {
      label: 'Mã QR tra cứu',
      items: [
        {
          label: 'Hiển thị QR Phiếu tiếp nhận',
          icon: 'pi pi-qrcode',
          disabled: !can('dossier.view'),
          command: () => openQrModal(row, 'receipt'),
        },
        {
          label: hasOfficialGcn
            ? `Hiển thị QR Giấy chứng nhận (${row.official_gcn_count} GCN)`
            : 'Hiển thị QR Giấy chứng nhận (chưa cấp)',
          icon: 'pi pi-verified',
          disabled: !can('dossier.view') || !hasOfficialGcn,
          command: () => openQrModal(row, 'gcn'),
        },
      ],
    },
    { separator: true },
    {
      label: 'Báo giá & Biểu mẫu nhanh',
      items: [
        {
          label: 'Xuất Báo giá dịch vụ (bg.docx)',
          icon: 'pi pi-calculator',
          disabled: !can('quote.export'),
          command: () => exportQuickDoc(row, `/dossiers/${row.id}/quote/export`, 'Bao_Gia'),
        },
        {
          label: Number(row.product_count || 0) > 1
            ? `Xuất Phiếu đánh giá hồ sơ (${row.product_count} SP .zip)`
            : 'Xuất Phiếu đánh giá hồ sơ (.docx)',
          icon: 'pi pi-file-check',
          disabled: !can('dossier.export_pdg'),
          command: () => exportQuickDoc(row, `/dossiers/${row.id}/exports/pdg`, 'Phieu_DGHS', Number(row.product_count || 0) > 1 ? 'zip' : 'docx'),
        },
        {
          label: 'Xuất Phiếu đề xuất ký duyệt (.docx)',
          icon: 'pi pi-file-edit',
          disabled: !can('dossier.export_pdg'),
          command: () => exportQuickDoc(row, `/dossiers/${row.id}/exports/dxpd`, 'Phieu_DXPD'),
        },
        {
          label: 'Tải trọn bộ Giấy chứng nhận (.zip)',
          icon: 'pi pi-download',
          disabled: !can('certificate.export') || !hasOfficialGcn,
          command: () => exportQuickDoc(row, `/dossiers/${row.id}/certificates/export-zip`, 'Bo_GCN', 'zip'),
        },
      ],
    },
  ]
}

function toggleActionMenu(event, row) {
  activeRow.value = row
  actionMenuItems.value = buildMenuItems(row)
  actionMenuRef.value?.toggle(event)
}

async function openQrModal(row, type) {
  qrData.value = null
  qrDialog.value = true
  qrLoading.value = true
  try {
    qrData.value = await http.get(`/dossiers/${row.id}/qr-codes`, { params: { type } })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được mã QR', detail: err.message, life: 4000 })
    qrDialog.value = false
  } finally {
    qrLoading.value = false
  }
}

function downloadDataUrl(dataUrl, filename) {
  if (!dataUrl) return
  const a = document.createElement('a')
  a.href = dataUrl
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
}

async function copyText(text) {
  try {
    await navigator.clipboard.writeText(text)
    toast.add({ severity: 'success', summary: 'Đã sao chép', detail: text, life: 2500 })
  } catch {
    toast.add({ severity: 'warn', summary: 'Không sao chép tự động được', detail: text, life: 3500 })
  }
}

async function exportQuickDoc(row, endpoint, prefix, ext = 'docx') {
  exportingId.value = row.id
  try {
    const safe = String(row.so_ho_so || row.id).replace(/[^A-Za-z0-9_-]/g, '_')
    const fname = await http.download(endpoint, {}, `${prefix}_${safe}.${ext}`)
    toast.add({ severity: 'success', summary: 'Đã tải tệp', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể xuất tệp', detail: err.message, life: 4500 })
  } finally {
    exportingId.value = null
  }
}

async function loadStatusCounts() {
  try {
    const data = await http.get('/dossiers/status-counts', { silent: true })
    statusSummary.value = {
      total_all: data.total_all || 0,
      by_status: data.by_status || [],
    }
  } catch {
    // ignore silent failure
  }
}

async function loadDossiers() {
  loading.value = true
  try {
    const { data, meta } = await http.get('/dossiers', {
      withMeta: true,
      params: {
        q: filters.q,
        trang_thai: filters.trang_thai,
        ma_i: filters.ma_i,
        pt: filters.pt,
        overdue_only: filters.overdue_only ? '1' : '',
        due_soon: filters.due_soon ? '1' : '',
        date_from: filters.date_from,
        date_to: filters.date_to,
        assigned: filters.assigned,
        show_completed: filters.show_completed ? '1' : '0',
        page: filters.page,
        per_page: filters.per_page,
      },
    })
    items.value = data?.items || []
    totalRecords.value = meta?.total ?? items.value.length
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được danh sách hồ sơ', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function searchNow() {
  filters.page = 1
  loadDossiers()
}

function selectStatusPill(status) {
  filters.trang_thai = filters.trang_thai === status ? '' : status
  filters.page = 1
  loadDossiers()
}

function resetFilters() {
  filters.q = ''
  filters.trang_thai = ''
  filters.ma_i = ''
  filters.pt = ''
  filters.overdue_only = false
  filters.due_soon = false
  filters.date_from = ''
  filters.date_to = ''
  filters.assigned = ''
  filters.show_completed = true
  filters.page = 1
  if (Object.keys(route.query || {}).length > 0) {
    router.replace({ query: {} })
  }
  loadDossiers()
}

function onPage(event) {
  filters.page = (event.page ?? 0) + 1
  filters.per_page = event.rows ?? 25
  loadDossiers()
}

function openDetail(row) {
  router.push({ name: 'dossier-detail', params: { id: row.id } })
}

function isOnlyNewRegistration(row) {
  const sts = getRowStatuses(row)
  return sts.length > 0 && sts.every((s) => ['Đăng ký mới', 'KH đăng ký mới', 'Chờ bổ sung hồ sơ'].includes(s))
}

function openReturnOnlineDialog(row) {
  returnOnlineTarget.value = row
  returnOnlineReason.value = row.online_return_reason || ''
  returnOnlineDialog.value = true
}

async function submitReturnOnline() {
  if (!returnOnlineTarget.value) return
  if (!returnOnlineReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập rõ nội dung cần khách hàng bổ sung.', life: 3500 })
    return
  }
  returnOnlineSaving.value = true
  try {
    const res = await http.post(`/dossiers/${returnOnlineTarget.value.id}/return-online`, {
      reason: returnOnlineReason.value.trim(),
    })
    toast.add({
      severity: res.email_error ? 'warn' : 'success',
      summary: 'Đã trả lại KH bổ sung',
      detail: res.message,
      life: 4500,
    })
    returnOnlineDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    returnOnlineSaving.value = false
  }
}

function confirmReceive(row) {
  receiveTarget.value = row
  Object.assign(receiveForm, {
    hinhthuc_combo: row.hinhthuc_combo || 'Không Combo',
    combo_hd: row.combo_hd || '',
    combo_dg: row.combo_dg !== null && row.combo_dg !== undefined ? Number(row.combo_dg) : null,
    combo_so_hoa_don: row.combo_so_hoa_don || '',
    combo_ngay_thu: row.combo_ngay_thu || '',
  })
  receiveDialog.value = true
}

async function submitReceive() {
  if (!receiveTarget.value) return
  receiveSaving.value = true
  try {
    const res = await http.post(`/dossiers/${receiveTarget.value.id}/receive`, { ...receiveForm })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4000 })
    receiveDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    receiveSaving.value = false
  }
}

function openComboDialog(row) {
  comboTarget.value = row
  Object.assign(comboForm, {
    hinhthuc_combo: row.hinhthuc_combo || 'Không Combo',
    combo_hd: row.combo_hd || '',
    combo_dg: row.combo_dg !== null && row.combo_dg !== undefined ? Number(row.combo_dg) : null,
    combo_so_hoa_don: row.combo_so_hoa_don || '',
    combo_ngay_thu: row.combo_ngay_thu || '',
  })
  comboDialog.value = true
}

async function saveCombo() {
  if (!comboTarget.value) return
  comboSaving.value = true
  try {
    const res = await http.patch(`/dossiers/${comboTarget.value.id}/combo`, {
      ...comboForm,
    })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3000 })
    comboDialog.value = false
    await loadDossiers()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể đổi Combo', detail: err.message, life: 4500 })
  } finally {
    comboSaving.value = false
  }
}

function openStopReqDialog(row) {
  stopTarget.value = row
  stopReason.value = ''
  stopReqDialog.value = true
}

async function submitStopRequest() {
  if (!stopTarget.value) return
  if (!stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Vui lòng nhập rõ nội dung / lý do dừng xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${stopTarget.value.id}/stop`, { reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã gửi yêu cầu dừng xử lý', detail: res.message, life: 4000 })
    stopReqDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể gửi yêu cầu dừng', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

function openStopDecDialog(row) {
  stopTarget.value = row
  stopReason.value = ''
  stopDecDialog.value = true
}

async function submitStopDecision(decision) {
  if (!stopTarget.value) return
  if (decision === 'reject' && !stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do từ chối dừng xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${stopTarget.value.id}/stop/decision`, { decision, reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã xử lý yêu cầu dừng', detail: res.message, life: 4000 })
    stopDecDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi phê duyệt dừng', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

function openResumeReqDialog(row) {
  stopTarget.value = row
  stopReason.value = ''
  resumeReqDialog.value = true
}

async function submitResumeRequest() {
  if (!stopTarget.value) return
  if (!stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Vui lòng nhập nội dung đề nghị tiếp tục xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${stopTarget.value.id}/resume`, { reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã gửi đề nghị tiếp tục', detail: res.message, life: 4000 })
    resumeReqDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể gửi đề nghị', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

function openResumeDecDialog(row) {
  stopTarget.value = row
  stopReason.value = ''
  resumeDecDialog.value = true
}

async function submitResumeDecision(decision) {
  if (!stopTarget.value) return
  if (decision === 'reject' && !stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do từ chối tiếp tục xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${stopTarget.value.id}/resume/decision`, { decision, reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã xử lý yêu cầu tiếp tục', detail: res.message, life: 4000 })
    resumeDecDialog.value = false
    await Promise.all([loadDossiers(), loadStatusCounts()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi phê duyệt tiếp tục', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

async function exportReceipt(row) {
  exportingId.value = row.id
  try {
    const fname = await http.download(
      `/dossiers/${row.id}/exports/receipt`,
      {},
      `Phieu_Tiep_Nhan_${String(row.so_ho_so || row.id).replace(/[^A-Za-z0-9_-]/g, '_')}.docx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất Phiếu tiếp nhận', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất file', detail: err.message, life: 4500 })
  } finally {
    exportingId.value = null
  }
}

function confirmDelete(row) {
  confirm.require({
    message: `Xóa hoàn toàn hồ sơ "${row.so_ho_so}" (trạng thái Đăng ký mới)? Thao tác này không thể hoàn tác.`,
    header: 'Xác nhận xóa hồ sơ',
    icon: 'pi pi-exclamation-triangle',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Xóa hồ sơ',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.delete(`/dossiers/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: res.message, life: 3000 })
        await Promise.all([loadDossiers(), loadStatusCounts()])
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Không thể xóa', detail: err.message, life: 4500 })
      }
    },
  })
}

function statusSeverity(statusStr) {
  const s = String(statusStr || '')
  if (s.includes('Hoàn thành') || s.includes('Đã trả GCN') || s.includes('Đã phê duyệt') || s.includes('Cấp GCN,') || s.includes('Không cấp GCN, cấp TBP')) return 'success'
  if (s.includes('Đăng ký mới')) return 'info'
  if (s.includes('Chờ bổ sung')) return 'warn'
  if (s.includes('Chờ phân công') || s.includes('Chờ xử lý') || s.includes('Đang xử lý')) return 'warn'
  if (s.includes('Dừng') || s.includes('Hủy') || s.includes('Không cấp')) return 'danger'
  return 'secondary'
}

function deadlineSeverity(state) {
  if (state === 'overdue') return 'danger'
  if (state === 'due_soon') return 'warn'
  if (state === 'on_track') return 'info'
  return 'secondary'
}

function regionLabel(maI) {
  if (maI === 'A') return 'MB'
  if (maI === 'B') return 'MN'
  if (maI === 'C') return 'MT'
  return maI || '-'
}

onMounted(() => {
  applyRouteQuery()
  loadStatusCounts()
  loadDossiers()
})
</script>

<template>
  <div class="space-y-4">
    <!-- Header -->
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Danh sách Hồ sơ Chứng nhận hợp quy</h1>
        <p class="text-slate-500 mt-0.5">
          Quản lý tiếp nhận, theo dõi hạn xử lý và tra cứu trạng thái hồ sơ trong phạm vi được phân quyền.
        </p>
      </div>
      <div class="flex flex-wrap items-center gap-2">
        <Button
          v-permission="'dossier.create'"
          label="Đăng ký hồ sơ mới"
          icon="pi pi-plus"
          size="small"
          @click="router.push({ name: 'dossier-create' })"
        />
        <Button
          v-permission="'search.view'"
          label="Tra cứu & Xuất 55 trường"
          icon="pi pi-search"
          severity="secondary"
          outlined
          size="small"
          @click="router.push({ name: 'search' })"
        />
        <Button
          icon="pi pi-refresh"
          severity="secondary"
          outlined
          size="small"
          :loading="loading"
          title="Tải lại"
          @click="loadStatusCounts(); loadDossiers()"
        />
      </div>
    </div>

    <!-- Banner bộ lọc từ Dashboard -->
    <div
      v-if="hasDashboardFilter()"
      class="bg-sky-50 border border-sky-200 rounded-lg px-3 py-2 flex flex-wrap items-center justify-between gap-2 text-sky-800"
    >
      <span>
        <i class="pi pi-filter mr-1" />
        Đang lọc theo liên kết từ Dashboard:
        <template v-if="filters.trang_thai">trạng thái [{{ filters.trang_thai.split(',').join(', ') }}]</template>
        <template v-if="filters.due_soon"> · sắp đến hạn trong 2 ngày</template>
        <template v-if="filters.overdue_only"> · quá hạn</template>
        <template v-if="filters.assigned"> · do tôi {{ filters.assigned === 'nxl' ? 'xử lý' : 'thẩm định' }}</template>
        <template v-if="filters.date_from || filters.date_to"> · tiếp nhận {{ filters.date_from || '...' }} → {{ filters.date_to || '...' }}</template>
      </span>
      <Button label="Bỏ lọc" icon="pi pi-times" severity="secondary" text size="small" @click="resetFilters" />
    </div>

    <!-- Status filter pills -->
    <div class="bg-white border border-slate-200 rounded-lg px-3 py-2.5 flex flex-wrap items-center gap-1.5">
      <button
        type="button"
        class="px-2.5 py-1 rounded border transition cursor-pointer"
        :class="
          filters.trang_thai === ''
            ? 'bg-sky-600 text-white border-sky-600'
            : 'bg-slate-50 text-slate-700 border-slate-200 hover:bg-slate-100'
        "
        @click="selectStatusPill('')"
      >
        Tất cả ({{ statusSummary.total_all }})
      </button>
      <button
        v-for="st in statusSummary.by_status"
        :key="st.trang_thai"
        type="button"
        class="px-2.5 py-1 rounded border transition cursor-pointer"
        :class="
          filters.trang_thai === st.trang_thai
            ? 'bg-sky-600 text-white border-sky-600'
            : 'bg-white text-slate-700 border-slate-200 hover:bg-slate-50'
        "
        @click="selectStatusPill(st.trang_thai)"
      >
        {{ st.trang_thai || 'Chưa xác định' }} ({{ st.total_dossiers }})
      </button>
    </div>

    <!-- Filter bar -->
    <div class="bg-white border border-slate-200 rounded-lg p-3 space-y-3">
      <div class="grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center">
        <div class="md:col-span-4">
          <InputText
            v-model="filters.q"
            placeholder="Tìm số HS, tên DN, MST, ký hiệu, tên SP, số GCN, NXL..."
            class="w-full"
            @keyup.enter="searchNow"
          />
        </div>
        <div class="md:col-span-2">
          <Select
            v-model="filters.ma_i"
            :options="regionOptions"
            option-label="label"
            option-value="value"
            placeholder="Miền"
            class="w-full"
            @change="searchNow"
          />
        </div>
        <div class="md:col-span-2">
          <Select
            v-model="filters.pt"
            :options="ptOptions"
            option-label="label"
            option-value="value"
            placeholder="Phương thức"
            class="w-full"
            @change="searchNow"
          />
        </div>
        <div class="md:col-span-4 flex flex-wrap items-center justify-end gap-3">
          <label class="flex items-center gap-1.5 text-slate-700 cursor-pointer">
            <Checkbox v-model="filters.overdue_only" :binary="true" @change="searchNow" />
            <span>Chỉ quá hạn</span>
          </label>
          <label class="flex items-center gap-1.5 text-slate-700 cursor-pointer">
            <Checkbox v-model="filters.show_completed" :binary="true" @change="searchNow" />
            <span>Hiện đã hoàn thành</span>
          </label>
          <Button label="Lọc" icon="pi pi-filter" size="small" @click="searchNow" />
          <Button label="Đặt lại" severity="secondary" text size="small" @click="resetFilters" />
        </div>
      </div>

      <!-- DataTable -->
      <DataTable
        :value="items"
        :loading="loading"
        lazy
        paginator
        :rows="filters.per_page"
        :total-records="totalRecords"
        :rows-per-page-options="[15, 25, 50, 100]"
        striped-rows
        size="small"
        responsive-layout="scroll"
        @page="onPage"
      >
        <template #empty>
          <div class="text-center py-8 text-slate-500">Không có hồ sơ nào phù hợp điều kiện lọc.</div>
        </template>

        <Column header="Số hồ sơ" style="min-width: 155px">
          <template #body="{ data }">
            <div class="flex items-start gap-1.5">
              <span
                v-if="data.is_unread"
                class="w-2 h-2 rounded-full bg-rose-500 mt-1.5 shrink-0"
                title="Có đợt phê duyệt mới chưa đọc"
              ></span>
              <div>
                <div class="flex flex-wrap items-center gap-1.5">
                  <button
                    type="button"
                    class="text-sky-700 hover:underline text-left cursor-pointer"
                    @click="openDetail(data)"
                  >
                    {{ data.so_ho_so }}
                  </button>
                  <Tag v-if="data.is_online_submission" value="Online" severity="info" />
                </div>
                <div class="text-slate-500">
                  {{ regionLabel(data.ma_i) }} · {{ data.ngay_dang_ky || '-' }}
                  <span v-if="Number(data.attachment_count || 0) > 0" class="text-sky-700 ml-1">
                    · {{ data.attachment_count }} tệp đính kèm
                  </span>
                </div>
              </div>
            </div>
          </template>
        </Column>

        <Column header="Doanh nghiệp đề nghị CNHQ" style="min-width: 220px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-2" :title="data.don_vi_de_nghi_cnhq_vn">
              {{ data.don_vi_de_nghi_cnhq_vn || '-' }}
            </div>
            <div class="text-slate-500">MST: {{ data.ma_so_dn || '-' }}</div>
          </template>
        </Column>

        <Column header="Sản phẩm & Ký hiệu" style="min-width: 220px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-1" :title="data.ten_sp_summary">
              ({{ data.product_count }} SP) {{ data.ten_sp_summary || '-' }}
            </div>
            <div class="text-slate-500 line-clamp-1" :title="data.ky_hieu_summary">
              {{ data.ky_hieu_summary || '-' }}
            </div>
          </template>
        </Column>

        <Column header="PT / Combo" style="min-width: 120px">
          <template #body="{ data }">
            <div>PT: {{ data.methods_summary || '-' }}</div>
            <div v-if="data.hinhthuc_combo && data.hinhthuc_combo !== 'Không Combo'" class="text-amber-700">
              {{ data.hinhthuc_combo }}
            </div>
            <div v-else class="text-slate-400">Không Combo</div>
          </template>
        </Column>

        <Column header="Trạng thái" style="min-width: 150px">
          <template #body="{ data }">
            <Tag :value="data.trang_thai_summary || 'Chưa rõ'" :severity="statusSeverity(data.trang_thai_summary)" />
            <div v-if="data.official_gcn_count > 0" class="text-emerald-700 mt-0.5">
              Đã cấp {{ data.official_gcn_count }} GCN
            </div>
            <div
              v-if="data.online_return_reason && String(data.trang_thai_summary || '').includes('Chờ bổ sung')"
              class="text-xs text-amber-700 mt-0.5 line-clamp-2"
              :title="data.online_return_reason"
            >
              {{ data.online_return_reason }}
            </div>
          </template>
        </Column>

        <Column header="Cán bộ phụ trách" style="min-width: 155px">
          <template #body="{ data }">
            <div class="text-slate-700">XL: {{ data.nguoi_xu_ly || '-' }}</div>
            <div class="text-slate-500">TĐ: {{ data.nguoi_tham_dinh || '-' }}</div>
          </template>
        </Column>

        <Column header="Hạn xử lý" style="min-width: 115px">
          <template #body="{ data }">
            <Tag
              v-if="data.deadline"
              :value="data.deadline"
              :severity="deadlineSeverity(data.deadline_state)"
            />
            <span v-else class="text-slate-400">-</span>
          </template>
        </Column>

        <Column header="Thao tác" style="width: 78px" header-class="text-center" body-class="text-center">
          <template #body="{ data }">
            <Button
              icon="pi pi-ellipsis-v"
              severity="secondary"
              text
              rounded
              size="small"
              :loading="exportingId === data.id"
              aria-haspopup="true"
              aria-controls="dossier_row_menu"
              title="Mở menu thao tác"
              @click="toggleActionMenu($event, data)"
            />
          </template>
        </Column>
      </DataTable>
    </div>

    <!-- Popup Menu 3 chấm dọc -->
    <Menu id="dossier_row_menu" ref="actionMenuRef" :model="actionMenuItems" :popup="true" />

    <!-- Dialog hiển thị QR Phiếu tiếp nhận / QR Giấy chứng nhận -->
    <Dialog
      v-model:visible="qrDialog"
      :header="qrData?.type === 'gcn' ? `QR Giấy chứng nhận — HS ${qrData?.so_ho_so || ''}` : `QR Phiếu tiếp nhận — HS ${qrData?.so_ho_so || ''}`"
      modal
      class="w-full max-w-2xl mx-4"
    >
      <div v-if="qrLoading" class="py-10 text-center text-slate-500">
        <i class="pi pi-spin pi-spinner mr-2"></i>Đang tạo mã QR...
      </div>

      <!-- QR Phiếu tiếp nhận -->
      <div v-else-if="qrData?.type === 'receipt'" class="flex flex-col items-center gap-3 py-2">
        <div class="text-slate-700 text-center">
          <div>Hồ sơ: <span class="text-slate-900">{{ qrData.so_ho_so }}</span></div>
          <div class="text-slate-500">{{ qrData.don_vi }}</div>
        </div>
        <div class="p-3 bg-white border border-slate-200 rounded-lg shadow-sm">
          <img
            v-if="qrData.image_data_url"
            :src="qrData.image_data_url"
            alt="QR Phiếu tiếp nhận"
            class="w-60 h-60 object-contain"
          />
        </div>
        <div class="text-slate-500 break-all text-center">
          Link tra cứu:
          <a :href="qrData.qr_url" target="_blank" rel="noopener noreferrer" class="text-sky-700 hover:underline">
            {{ qrData.qr_url }}
          </a>
        </div>
        <div class="flex items-center gap-2">
          <Button
            label="Tải ảnh QR (.jpg)"
            icon="pi pi-download"
            size="small"
            @click="downloadDataUrl(qrData.image_data_url, `QR_PhieuTiepNhan_${String(qrData.so_ho_so).replace(/[^A-Za-z0-9_-]/g, '_')}.jpg`)"
          />
          <Button
            label="Copy link tra cứu"
            icon="pi pi-copy"
            severity="secondary"
            outlined
            size="small"
            @click="copyText(qrData.qr_url)"
          />
        </div>
      </div>

      <!-- QR Giấy chứng nhận -->
      <div v-else-if="qrData?.type === 'gcn'" class="space-y-3 py-1">
        <div class="text-slate-600">
          {{ qrData.don_vi }} · Tổng {{ (qrData.items || []).length }} Giấy chứng nhận chính thức
        </div>
        <div v-if="!qrData.items || qrData.items.length === 0" class="py-6 text-center text-slate-500">
          Hồ sơ chưa có Giấy chứng nhận chính thức nào.
        </div>
        <div v-else class="grid grid-cols-1 md:grid-cols-2 gap-3 max-h-[65vh] overflow-y-auto pr-1">
          <div
            v-for="item in qrData.items"
            :key="item.product_id"
            class="border border-slate-200 rounded-lg p-3 flex flex-col items-center gap-2 bg-slate-50/50"
          >
            <div class="w-full text-center">
              <div class="text-slate-900">{{ item.so_gcn }}</div>
              <div class="text-slate-500 line-clamp-1" :title="item.ten_san_pham_vn">
                STT {{ item.stt }} · {{ item.ky_hieu }} ({{ item.ten_san_pham_vn }})
              </div>
              <div class="text-slate-400">Ngày cấp: {{ item.ngay_cap_gcn || '-' }}</div>
            </div>
            <div class="p-2 bg-white border border-slate-200 rounded">
              <img
                v-if="item.image_data_url"
                :src="item.image_data_url"
                :alt="`QR ${item.so_gcn}`"
                class="w-44 h-44 object-contain"
              />
            </div>
            <div class="flex items-center gap-1.5">
              <Button
                label="Tải ảnh"
                icon="pi pi-download"
                size="small"
                @click="downloadDataUrl(item.image_data_url, `QR_GCN_${item.so_gcn}.jpg`)"
              />
              <Button
                label="Copy link"
                icon="pi pi-copy"
                severity="secondary"
                outlined
                size="small"
                @click="copyText(item.qr_url)"
              />
            </div>
          </div>
        </div>
      </div>

      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="qrDialog = false" />
      </template>
    </Dialog>

    <!-- Dialog thiết lập Combo -->
    <Dialog v-model:visible="comboDialog" header="Thiết lập hình thức & Thu tiền Combo" modal :style="{ width: '540px' }">
      <div v-if="comboTarget" class="space-y-3 text-[13px]">
        <div class="text-slate-600">
          Hồ sơ: <strong class="text-slate-900">{{ comboTarget.so_ho_so }}</strong>
        </div>
        <div class="space-y-1">
          <label class="block text-slate-700">Hình thức Combo</label>
          <Select
            v-model="comboForm.hinhthuc_combo"
            :options="comboOptions"
            option-label="label"
            option-value="value"
            class="w-full"
          />
        </div>
        <div v-if="comboForm.hinhthuc_combo !== 'Không Combo'" class="grid grid-cols-1 sm:grid-cols-2 gap-3 rounded-lg border border-amber-200 bg-amber-50/50 p-3">
          <div class="space-y-1">
            <label class="block text-slate-600">Số hợp đồng Combo (tùy chọn)</label>
            <InputText v-model="comboForm.combo_hd" placeholder="Số HĐ Combo..." class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Số tiền đã thu (VNĐ, tùy chọn)</label>
            <InputNumber v-model="comboForm.combo_dg" :min="0" fluid placeholder="0" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Số hóa đơn / Chứng từ (tùy chọn)</label>
            <InputText v-model="comboForm.combo_so_hoa_don" placeholder="Số hóa đơn..." class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Ngày thu tiền (tùy chọn)</label>
            <InputText v-model="comboForm.combo_ngay_thu" type="date" class="w-full" />
          </div>
        </div>
        <div class="text-slate-500 bg-slate-50 border border-slate-200 rounded p-2.5">
          Lưu ý: Chọn "Combo toàn phần" sẽ tự động tắt cờ cấp Thông báo phí; chọn hình thức khác sẽ bật lại cờ cấp Thông báo phí. Không thể thay đổi nếu hồ sơ đã ban hành Thông báo phí chính thức.
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="comboDialog = false" />
        <Button label="Lưu Combo" icon="pi pi-check" size="small" :loading="comboSaving" @click="saveCombo" />
      </template>
    </Dialog>

    <!-- Dialog Tiếp nhận chính thức (+ nhập thông tin Combo tùy chọn) -->
    <Dialog v-model:visible="receiveDialog" header="Xác nhận Tiếp nhận chính thức hồ sơ" modal :style="{ width: '540px' }">
      <div v-if="receiveTarget" class="space-y-3 text-[13px]">
        <Message severity="info" :closable="false">
          Tiếp nhận chính thức hồ sơ <strong>{{ receiveTarget.so_ho_so }}</strong> và chuyển sang trạng thái <strong>Chờ phân công</strong>.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Hình thức Combo</label>
          <Select
            v-model="receiveForm.hinhthuc_combo"
            :options="comboOptions"
            option-label="label"
            option-value="value"
            class="w-full"
          />
        </div>
        <div v-if="receiveForm.hinhthuc_combo !== 'Không Combo'" class="grid grid-cols-1 sm:grid-cols-2 gap-3 rounded-lg border border-amber-200 bg-amber-50/50 p-3">
          <div class="space-y-1">
            <label class="block text-slate-600">Số hợp đồng Combo (tùy chọn)</label>
            <InputText v-model="receiveForm.combo_hd" placeholder="Số HĐ Combo..." class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Số tiền đã thu (VNĐ, tùy chọn)</label>
            <InputNumber v-model="receiveForm.combo_dg" :min="0" fluid placeholder="0" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Số hóa đơn / Chứng từ (tùy chọn)</label>
            <InputText v-model="receiveForm.combo_so_hoa_don" placeholder="Số hóa đơn..." class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Ngày thu tiền (tùy chọn)</label>
            <InputText v-model="receiveForm.combo_ngay_thu" type="date" class="w-full" />
          </div>
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="receiveDialog = false" />
        <Button label="Xác nhận tiếp nhận" icon="pi pi-check-circle" severity="success" size="small" :loading="receiveSaving" @click="submitReceive" />
      </template>
    </Dialog>

    <!-- Dialog Yêu cầu Dừng xử lý -->
    <Dialog v-model:visible="stopReqDialog" header="Yêu cầu Dừng xử lý hồ sơ" modal :style="{ width: '480px' }">
      <div v-if="stopTarget" class="space-y-3">
        <div class="text-slate-600">Hồ sơ: <span class="text-slate-900">{{ stopTarget.so_ho_so }}</span></div>
        <Message severity="warn" :closable="false">
          Hồ sơ sẽ chuyển sang trạng thái <strong>Chờ phê duyệt dừng xử lý</strong>. Chỉ cán bộ có quyền phê duyệt (quyenpd) hoặc Giám đốc mới có quyền duyệt.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Nội dung / Lý do dừng xử lý *</label>
          <Textarea v-model="stopReason" rows="3" placeholder="Ghi rõ lý do dừng xử lý..." class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="stopReqDialog = false" />
        <Button label="Gửi phê duyệt dừng" icon="pi pi-send" severity="danger" size="small" :loading="stopSaving" @click="submitStopRequest" />
      </template>
    </Dialog>

    <!-- Dialog Phê duyệt / Từ chối Dừng xử lý -->
    <Dialog v-model:visible="stopDecDialog" header="Phê duyệt yêu cầu Dừng xử lý" modal :style="{ width: '480px' }">
      <div v-if="stopTarget" class="space-y-3">
        <div class="text-slate-600">Hồ sơ: <span class="text-slate-900">{{ stopTarget.so_ho_so }}</span></div>
        <Message severity="info" :closable="false">
          Phê duyệt sẽ chuyển trạng thái sang <strong>Dừng xử lý</strong>. Từ chối sẽ trả hồ sơ về trạng thái trước đó.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Ý kiến phê duyệt / Lý do từ chối (bắt buộc khi từ chối)</label>
          <Textarea v-model="stopReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="stopDecDialog = false" />
        <Button label="Từ chối" severity="danger" outlined size="small" :loading="stopSaving" @click="submitStopDecision('reject')" />
        <Button label="Phê duyệt dừng" severity="success" size="small" :loading="stopSaving" @click="submitStopDecision('approve')" />
      </template>
    </Dialog>

    <!-- Dialog Đề nghị Tiếp tục xử lý -->
    <Dialog v-model:visible="resumeReqDialog" header="Đề nghị Tiếp tục xử lý hồ sơ" modal :style="{ width: '480px' }">
      <div v-if="stopTarget" class="space-y-3">
        <div class="text-slate-600">Hồ sơ: <span class="text-slate-900">{{ stopTarget.so_ho_so }}</span></div>
        <Message severity="info" :closable="false">
          Hồ sơ sẽ chuyển sang trạng thái <strong>Chờ phê duyệt tiếp tục xử lý</strong> để Lãnh đạo (quyenpd / Giám đốc) xem xét duyệt.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Nội dung đề nghị tiếp tục xử lý *</label>
          <Textarea v-model="stopReason" rows="3" placeholder="Ghi rõ lý do / căn cứ tiếp tục xử lý..." class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="resumeReqDialog = false" />
        <Button label="Gửi phê duyệt tiếp tục" icon="pi pi-send" severity="success" size="small" :loading="stopSaving" @click="submitResumeRequest" />
      </template>
    </Dialog>

    <!-- Dialog Phê duyệt / Từ chối Tiếp tục xử lý -->
    <Dialog v-model:visible="resumeDecDialog" header="Phê duyệt yêu cầu Tiếp tục xử lý" modal :style="{ width: '480px' }">
      <div v-if="stopTarget" class="space-y-3">
        <div class="text-slate-600">Hồ sơ: <span class="text-slate-900">{{ stopTarget.so_ho_so }}</span></div>
        <Message severity="info" :closable="false">
          Phê duyệt sẽ chuyển hồ sơ về <strong>Đang xử lý</strong>. Từ chối sẽ giữ nguyên trạng thái <strong>Dừng xử lý</strong>.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Ý kiến phê duyệt / Lý do từ chối (bắt buộc khi từ chối)</label>
          <Textarea v-model="stopReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="resumeDecDialog = false" />
        <Button label="Từ chối" severity="danger" outlined size="small" :loading="stopSaving" @click="submitResumeDecision('reject')" />
        <Button label="Phê duyệt tiếp tục" severity="success" size="small" :loading="stopSaving" @click="submitResumeDecision('approve')" />
      </template>
    </Dialog>

    <!-- Dialog Trả lại hồ sơ Online cho KH bổ sung -->
    <Dialog v-model:visible="returnOnlineDialog" header="Trả lại hồ sơ Online cho khách hàng bổ sung" modal :style="{ width: '500px' }">
      <div v-if="returnOnlineTarget" class="space-y-3 text-[13px]">
        <div class="text-slate-600">
          Hồ sơ: <strong class="text-slate-900">{{ returnOnlineTarget.so_ho_so }}</strong> ·
          {{ returnOnlineTarget.don_vi_de_nghi_cnhq_vn }}
        </div>
        <Message severity="warn" :closable="false">
          Trạng thái hồ sơ sẽ chuyển thành <strong>Chờ bổ sung hồ sơ</strong> và hệ thống tự động gửi email thông báo nội dung cần bổ sung cho khách hàng.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700 font-medium">Nội dung cần khách hàng bổ sung / chỉnh sửa *</label>
          <Textarea
            v-model="returnOnlineReason"
            rows="4"
            placeholder="Ghi rõ giấy tờ còn thiếu hoặc thông tin cần chỉnh sửa..."
            class="w-full"
          />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="returnOnlineDialog = false" />
        <Button
          label="Trả lại &amp; Gửi Email"
          icon="pi pi-send"
          severity="warn"
          size="small"
          :loading="returnOnlineSaving"
          @click="submitReturnOnline"
        />
      </template>
    </Dialog>
  </div>
</template>
