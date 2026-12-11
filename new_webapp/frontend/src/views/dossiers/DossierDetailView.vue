<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import WorkflowActionBar from '@/components/workflow/WorkflowActionBar.vue'
import BatchWorkflowPanel from '@/components/workflow/BatchWorkflowPanel.vue'
import EvaluationSamplingPanel from '@/components/workflow/EvaluationSamplingPanel.vue'
import BillingCertificatesPanel from '@/components/billing/BillingCertificatesPanel.vue'

const route = useRoute()
const router = useRouter()
const toast = useToast()
const confirm = useConfirm()
const auth = useAuthStore()

const dossierId = computed(() => Number(route.params.id || 0))
const activeTab = ref('1')
const loading = ref(false)
const savingGeneral = ref(false)
const exportingReceipt = ref(false)
const recalculating = ref(false)

const dossier = ref(null)
const products = ref([])
const batches = ref([])
const feeNotices = ref([])
const attachments = ref([])
const attachmentsTotalBytes = ref(0)
const attachmentsMaxBytes = ref(150 * 1024 * 1024)
const returnOnlineDialog = ref(false)
const returnOnlineReason = ref('')
const returningOnline = ref(false)
const commentsInternal = ref([])
const commentsExternal = ref([])
const history = ref([])
const hsgomOptions = ref([])
const quymoOptions = ref([])
const canEditDetail = ref(true)
const editLockReason = ref('')

// Intake / Master data options for pickers
const catalogsLoaded = ref(false)
const catalogs = reactive({
  enterprises: [],
  products: [],
  qcvns: [],
  manufacturers: [],
  iso_certificates: [],
  labs: [],
  ttbs_templates: [],
})

// General form (cnhq_dossiers)
const generalForm = reactive({
  hinh_thuc_nop_hs: '',
  loaihinh_dn_cnhq: '',
  tra_kq_tai: '',
  hinh_thuc_tra: '',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
  ghichu: '',
  hsgom: [],
  dn1_id: null,
  don_vi_de_nghi_cnhq_vn: '',
  don_vi_de_nghi_cnhq_en: '',
  ma_so_dn: '',
  quymo: '',
  dia_chi_dang_ky_kinh_doanh: '',
  dia_chi_en: '',
  email_nhan_hoa_don: '',
  dn2_id: null,
  ten_don_vi_bao_phi: '',
  ma_so_dn_bao_phi: '',
  dia_chi_dkkd_don_vi_bao_phi: '',
  email_dvbp: '',
  dn3_id: null,
  nguoi_lien_he: '',
  so_dien_thoai: '',
  email_nlh: '',
  cccd: '',
})

const nopOptions = ['Nộp HS trực tiếp', 'Nộp qua bưu điện', 'Nộp trực tuyến / Email']
const loaiHinhOptions = ['Chứng nhận mới', 'Chứng nhận mở rộng', 'Chứng nhận lại', 'Đánh giá giám sát']
const traTaiOptions = ['Trả KQ tại MB', 'Trả KQ tại MN', 'Trả KQ tại MT']
const htTraOptions = ['Trả trực tiếp', 'Gửi chuyển phát nhanh', 'Trả bản điện tử']
const comboOptions = ['Không Combo', 'Combo 1 phần', 'Combo toàn phần']
const ptOptions = [
  { label: 'Phương thức 3', value: '3' },
  { label: 'Phương thức 7', value: '7' },
]
const nguonGocOptions = ['Nhập khẩu', 'Sản xuất trong nước']
const docTypeOptions = [
  { label: 'Tờ khai Hải quan (TKHQ)', value: 'TKHQ' },
  { label: 'Hóa đơn thương mại (HOA_DON)', value: 'HOA_DON' },
]

// Dialogs
const comboDialog = ref(false)
const comboSaving = ref(false)
const comboForm = reactive({
  hinhthuc_combo: 'Không Combo',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
})

const receiveDialog = ref(false)
const receiveSaving = ref(false)
const receiveForm = reactive({
  hinhthuc_combo: 'Không Combo',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
})

// Enterprise Re-pick Dialog
const dnDialog = ref(false)
const dnPick = reactive({ dn1_id: null, dn2_id: null, dn3_id: null })
const dn2Options = ref([])
const dn3Options = ref([])

// Add Product Dialog
const addProdDialog = ref(false)
const addProdSaving = ref(false)
const addProdForm = reactive({
  tensp_id: null,
  ten_san_pham_vn: '',
  ten_san_pham_en: '',
  ds_ky_hieu: '',
  nhanhieu: '',
  ma_hs: '',
  ma_loai_hinh_s: 'A',
  phuong_thuc_chung_nhan: '3',
  nguon_goc_nhap_khau_sxtn: 'Nhập khẩu',
  qcvn_list: [],
  thong_tin_bo_sung: '',
})

// Copy Product Dialog
const copyDialog = ref(false)
const copySaving = ref(false)
const copySource = ref(null)
const copyKyHieu = ref('')

// Edit Product 1-N Dialog
const editProdDialog = ref(false)
const editProdSaving = ref(false)
const editProdId = ref(null)
const editForm = reactive({
  tensp_id: null,
  ten_san_pham_vn: '',
  ten_san_pham_en: '',
  ky_hieu: '',
  nhanhieu: '',
  ma_hs: '',
  hsx_id: null,
  hang_san_xuat_vn: '',
  hang_san_xuat_en: '',
  phuong_thuc_chung_nhan: '3',
  nguon_goc_nhap_khau_sxtn: 'Nhập khẩu',
  ma_loai_hinh_s: 'A',
  ma_nhom_san_pham_ppp: '',
  ma_nguon_goc_tl: '',
  qcvn_list: [],
  ghi_chu_qcvn: '',
  thong_tin_bo_sung: '',
  cap_gcn: true,
  cap_tbp: true,
  apply_factories_all: false,
  apply_hsx_all: false,
  factories: [],
  test_reports: [],
  pt7_lot: {
    so_dang_ky_ktcl_pt7: '',
    ngay_xac_nhan_dang_ky_ktcl_pt7: '',
    so_luong_sp_cua_lo_hang_pt7: '',
    ghi_chu_thong_tin_lo_hang_pt7: '',
    docs: [],
  },
})
const quickPickIsoId = ref(null)
const quickPickLabId = ref(null)
const quickPickTtbs = ref('')

// Comments state
const newInternalText = ref('')
const newInternalNote = ref('')
const newExternalText = ref('')
const newExternalNote = ref('')
const savingComment = ref(false)
const editCommentDialog = ref(false)
const editCommentForm = reactive({ id: null, y_kien: '', ghi_chu: '' })

const canReceiveDossier = computed(() => {
  if (products.value.length === 0) return false
  return products.value.every((p) => ['Đăng ký mới', 'KH đăng ký mới', 'Chờ bổ sung hồ sơ'].includes(p.trang_thai))
})

const canReturnOnline = computed(() => {
  if (!dossier.value?.is_online_submission || products.value.length === 0) return false
  return products.value.every((p) => p.trang_thai === 'KH đăng ký mới')
})

const isPendingCustomerSupplement = computed(() => {
  return products.value.some((p) => p.trang_thai === 'Chờ bổ sung hồ sơ')
})

const canChangeCombo = computed(() => {
  if (products.value.length === 0) return false
  const terminal = ['Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'HS cũ', 'Kết thúc xử lý', 'Hủy']
  if (isSuperAdmin()) {
    return products.value.every((p) => !terminal.includes(String(p.trang_thai || '')))
  }
  const allowed = [
    'Đăng ký mới',
    'KH đăng ký mới',
    'Chờ bổ sung hồ sơ',
    'Chờ phân công',
    'Chờ xử lý',
    'Đang xử lý',
    'Thẩm định chưa nhất trí',
    'Thẩm định không nhất trí',
  ]
  return products.value.every((p) => allowed.includes(String(p.trang_thai || '')))
})

const editHsInvalid = computed(() => {
  const v = String(editForm.ma_hs || '').trim()
  return v !== '' && !/^\d{4}\.\d{2}\.\d{2}$/.test(v)
})

function isSuperAdmin() {
  return (auth.user?.roles || []).includes('SUPER_ADMIN')
}

function canEditOrDeleteComment(c) {
  return isSuperAdmin() || String(c.nguoi_y_kien || '') === String(auth.user?.hoten || '')
}

function splitQcvnSafe(raw) {
  if (!raw) return []
  const placeholder = '2G__COMMA__3G'
  const protectedStr = String(raw).replace(/2G\s*,\s*3G/gi, placeholder)
  return protectedStr
    .split(/[,;]+/)
    .map((s) => s.trim().replace(new RegExp(placeholder, 'g'), '2G, 3G'))
    .filter(Boolean)
}

async function ensureCatalogs() {
  if (catalogsLoaded.value) return
  try {
    const data = await http.get('/dossiers/intake-options')
    catalogs.enterprises = data.enterprises || []
    catalogs.products = data.products || []
    catalogs.qcvns = (data.qcvns || []).map((q) => ({ label: q.qcvn, value: q.qcvn }))
    catalogs.manufacturers = data.manufacturers || []
    catalogs.iso_certificates = data.iso_certificates || []
    catalogs.labs = data.labs || []
    catalogs.ttbs_templates = (data.ttbs_templates || []).map((t) => ({ label: t.ttbs, value: t.ttbs }))
    catalogsLoaded.value = true
  } catch {
    // ignore
  }
}

async function loadDossier(silentPoll = false) {
  if (!dossierId.value) return
  if (!silentPoll) {
    loading.value = true
  }
  try {
    const data = await http.get(`/dossiers/${dossierId.value}`, {
      params: silentPoll ? { silent_check: '1' } : undefined,
      silent: silentPoll,
    })
    dossier.value = data.dossier
    products.value = data.products || []
    batches.value = data.batches || []
    feeNotices.value = data.fee_notices || []
    attachments.value = data.attachments || []
    attachmentsTotalBytes.value = Number(data.attachments_total_bytes || 0)
    attachmentsMaxBytes.value = Number(data.attachments_max_bytes || 150 * 1024 * 1024)
    commentsInternal.value = data.comments_internal || []
    commentsExternal.value = data.comments_external || []
    history.value = data.history || []
    hsgomOptions.value = data.hsgom_options || []
    quymoOptions.value = data.quymo_options || []
    canEditDetail.value = data.can_edit_detail !== undefined ? Boolean(data.can_edit_detail) : true
    editLockReason.value = data.edit_lock_reason || ''

    const d = data.dossier || {}
    generalForm.hinh_thuc_nop_hs = d.hinh_thuc_nop_hs || 'Nộp HS trực tiếp'
    generalForm.loaihinh_dn_cnhq = d.loaihinh_dn_cnhq || 'Chứng nhận mới'
    generalForm.tra_kq_tai = d.tra_kq_tai || ''
    generalForm.hinh_thuc_tra = d.hinh_thuc_tra || ''
    generalForm.combo_hd = d.combo_hd || ''
    generalForm.combo_dg = d.combo_dg !== null && d.combo_dg !== undefined ? Number(d.combo_dg) : null
    generalForm.combo_so_hoa_don = d.combo_so_hoa_don || ''
    generalForm.combo_ngay_thu = d.combo_ngay_thu || ''
    generalForm.ghichu = d.ghichu || ''
    generalForm.hsgom = d.hsgom ? String(d.hsgom).split(',').map((s) => s.trim()).filter(Boolean) : []

    generalForm.dn1_id = d.dn1_id ? Number(d.dn1_id) : null
    generalForm.don_vi_de_nghi_cnhq_vn = d.don_vi_de_nghi_cnhq_vn || ''
    generalForm.don_vi_de_nghi_cnhq_en = d.don_vi_de_nghi_cnhq_en || ''
    generalForm.ma_so_dn = d.ma_so_dn || ''
    generalForm.quymo = d.quymo || ''
    generalForm.dia_chi_dang_ky_kinh_doanh = d.dia_chi_dang_ky_kinh_doanh || ''
    generalForm.dia_chi_en = d.dia_chi_en || ''
    generalForm.email_nhan_hoa_don = d.email_nhan_hoa_don || ''

    generalForm.dn2_id = d.dn2_id ? Number(d.dn2_id) : null
    generalForm.ten_don_vi_bao_phi = d.ten_don_vi_bao_phi || ''
    generalForm.ma_so_dn_bao_phi = d.ma_so_dn_bao_phi || ''
    generalForm.dia_chi_dkkd_don_vi_bao_phi = d.dia_chi_dkkd_don_vi_bao_phi || ''
    generalForm.email_dvbp = d.email_dvbp || ''

    generalForm.dn3_id = d.dn3_id ? Number(d.dn3_id) : null
    generalForm.nguoi_lien_he = d.nguoi_lien_he || ''
    generalForm.so_dien_thoai = d.so_dien_thoai || ''
    generalForm.email_nlh = d.email_nlh || ''
    generalForm.cccd = d.cccd || ''
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được hồ sơ', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

async function saveGeneral() {
  if (!generalForm.don_vi_de_nghi_cnhq_vn.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Tên doanh nghiệp đề nghị là bắt buộc.', life: 3500 })
    return
  }
  savingGeneral.value = true
  try {
    const res = await http.put(`/dossiers/${dossierId.value}`, { ...generalForm })
    toast.add({ severity: 'success', summary: 'Đã lưu', detail: res.message, life: 3000 })
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu thông tin chung', detail: err.message, life: 4500 })
  } finally {
    savingGeneral.value = false
  }
}

// Enterprise Picker Dialog (replaces frmChonDn, fixes MST bug)
async function openDnPicker() {
  await ensureCatalogs()
  dnPick.dn1_id = generalForm.dn1_id
  dnPick.dn2_id = generalForm.dn2_id
  dnPick.dn3_id = generalForm.dn3_id
  dn2Options.value = []
  dn3Options.value = []
  if (dnPick.dn1_id) {
    await onPickDn1(dnPick.dn1_id)
  }
  dnDialog.value = true
}

async function onPickDn1(dn1Id) {
  dn2Options.value = []
  dn3Options.value = []
  dnPick.dn2_id = null
  dnPick.dn3_id = null
  if (!dn1Id) return
  try {
    const res = await http.get(`/catalogs/enterprises/${dn1Id}/billing-units`)
    dn2Options.value = res.items || []
  } catch {
    dn2Options.value = []
  }
}

async function onPickDn2(dn2Id) {
  dn3Options.value = []
  dnPick.dn3_id = null
  if (!dn2Id) return
  try {
    const res = await http.get(`/catalogs/billing-units/${dn2Id}/contacts`)
    dn3Options.value = res.items || []
  } catch {
    dn3Options.value = []
  }
}

function applyDnPick() {
  const dn1 = catalogs.enterprises.find((e) => Number(e.id) === Number(dnPick.dn1_id))
  if (dn1) {
    generalForm.dn1_id = dn1.id
    generalForm.don_vi_de_nghi_cnhq_vn = dn1.don_vi_de_nghi_cnhq_vn || ''
    generalForm.don_vi_de_nghi_cnhq_en = dn1.don_vi_de_nghi_cnhq_en || ''
    generalForm.ma_so_dn = dn1.ma_so_dn || ''
    generalForm.dia_chi_dang_ky_kinh_doanh = dn1.dia_chi_dang_ky_kinh_doanh || ''
    generalForm.dia_chi_en = dn1.dia_chi_en || ''
    generalForm.email_nhan_hoa_don = dn1.email_nhan_hoa_don || ''
  }
  const dn2 = dn2Options.value.find((b) => Number(b.id) === Number(dnPick.dn2_id))
  if (dn2) {
    generalForm.dn2_id = dn2.id
    generalForm.ten_don_vi_bao_phi = dn2.ten_don_vi_bao_phi || ''
    generalForm.ma_so_dn_bao_phi = dn2.ma_so_dn_bao_phi || ''
    generalForm.dia_chi_dkkd_don_vi_bao_phi = dn2.dia_chi_dkkd_don_vi_bao_phi || ''
    generalForm.email_dvbp = dn2.email_dvbp || ''
  }
  const dn3 = dn3Options.value.find((c) => Number(c.id) === Number(dnPick.dn3_id))
  if (dn3) {
    generalForm.dn3_id = dn3.id
    generalForm.nguoi_lien_he = dn3.nguoi_lien_he || ''
    generalForm.so_dien_thoai = dn3.so_dien_thoai || ''
    generalForm.email_nlh = dn3.email_nlh || ''
    generalForm.cccd = dn3.cccd || ''
  }
  dnDialog.value = false
  toast.add({
    severity: 'info',
    summary: 'Đã điền thông tin DN',
    detail: 'Nhấn "Lưu thông tin chung" để ghi nhận vào CSDL.',
    life: 3500,
  })
}

// Header Actions
function confirmReceive() {
  const d = dossier.value || {}
  Object.assign(receiveForm, {
    hinhthuc_combo: d.hinhthuc_combo || 'Không Combo',
    combo_hd: d.combo_hd || '',
    combo_dg: d.combo_dg !== null && d.combo_dg !== undefined ? Number(d.combo_dg) : null,
    combo_so_hoa_don: d.combo_so_hoa_don || '',
    combo_ngay_thu: d.combo_ngay_thu || '',
  })
  receiveDialog.value = true
}

async function submitReceive() {
  receiveSaving.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/receive`, { ...receiveForm })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4000 })
    receiveDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    receiveSaving.value = false
  }
}

function openReturnOnlineDialog() {
  returnOnlineReason.value = dossier.value?.online_return_reason || ''
  returnOnlineDialog.value = true
}

async function submitReturnOnline() {
  if (!returnOnlineReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Vui lòng nhập rõ lý do/tài liệu cần khách hàng bổ sung.', life: 3500 })
    return
  }
  returningOnline.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/return-online`, {
      reason: returnOnlineReason.value.trim(),
    })
    toast.add({
      severity: res.email_error ? 'warn' : 'success',
      summary: 'Đã trả lại khách hàng bổ sung',
      detail: res.message,
      life: 4500,
    })
    returnOnlineDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    returningOnline.value = false
  }
}

function formatFileSize(bytes) {
  const b = Number(bytes || 0)
  if (b < 1024) return `${b} B`
  if (b < 1024 * 1024) return `${(b / 1024).toFixed(1)} KB`
  return `${(b / (1024 * 1024)).toFixed(2)} MB`
}

async function downloadAttachment(att) {
  try {
    await http.download(`/dossiers/${dossierId.value}/attachments/${att.id}/download`, {}, att.original_name)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được tệp', detail: err.message, life: 4000 })
  }
}

function openCombo() {
  const d = dossier.value || {}
  Object.assign(comboForm, {
    hinhthuc_combo: d.hinhthuc_combo || 'Không Combo',
    combo_hd: d.combo_hd || '',
    combo_dg: d.combo_dg !== null && d.combo_dg !== undefined ? Number(d.combo_dg) : null,
    combo_so_hoa_don: d.combo_so_hoa_don || '',
    combo_ngay_thu: d.combo_ngay_thu || '',
  })
  comboDialog.value = true
}

async function saveCombo() {
  comboSaving.value = true
  try {
    const res = await http.patch(`/dossiers/${dossierId.value}/combo`, { ...comboForm })
    toast.add({ severity: 'success', summary: 'Đã cập nhật Combo', detail: res.message, life: 3000 })
    comboDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    comboSaving.value = false
  }
}

async function recalculateCodes() {
  recalculating.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/recalculate-codes`)
    toast.add({ severity: 'success', summary: 'Đã tính lại mã PPP/TL', detail: res.message, life: 3500 })
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    recalculating.value = false
  }
}

async function exportReceipt() {
  exportingReceipt.value = true
  try {
    const fname = await http.download(
      `/dossiers/${dossierId.value}/exports/receipt`,
      {},
      `Phieu_Tiep_Nhan_${String(dossier.value?.so_ho_so || dossierId.value).replace(/[^A-Za-z0-9_-]/g, '_')}.docx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất Phiếu nhận', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất file', detail: err.message, life: 4500 })
  } finally {
    exportingReceipt.value = false
  }
}

// Add Product
async function openAddProduct() {
  await ensureCatalogs()
  Object.assign(addProdForm, {
    tensp_id: null,
    ten_san_pham_vn: '',
    ten_san_pham_en: '',
    ds_ky_hieu: '',
    nhanhieu: '',
    ma_hs: '',
    ma_loai_hinh_s: 'A',
    phuong_thuc_chung_nhan: '3',
    nguon_goc_nhap_khau_sxtn: 'Nhập khẩu',
    qcvn_list: [],
    thong_tin_bo_sung: '',
  })
  addProdDialog.value = true
}

function onSelectAddProdTemplate(tenspId) {
  const p = catalogs.products.find((x) => Number(x.id) === Number(tenspId))
  if (!p) return
  addProdForm.ten_san_pham_vn = p.ten_san_pham_vn || ''
  addProdForm.ten_san_pham_en = p.ten_san_pham_en || ''
  addProdForm.ma_loai_hinh_s = p.ma_s || 'A'
  if (p.qcvn) addProdForm.qcvn_list = splitQcvnSafe(p.qcvn)
}

async function submitAddProduct() {
  if (!addProdForm.ten_san_pham_vn.trim() || !addProdForm.ds_ky_hieu.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Nhập Tên sản phẩm và Ký hiệu.', life: 3500 })
    return
  }
  addProdSaving.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/products`, { ...addProdForm })
    toast.add({ severity: 'success', summary: 'Đã thêm sản phẩm', detail: res.message, life: 3000 })
    addProdDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi thêm sản phẩm', detail: err.message, life: 4500 })
  } finally {
    addProdSaving.value = false
  }
}

// Edit Product 1-N
async function openEditProduct(prod) {
  await ensureCatalogs()
  editProdId.value = prod.id
  editForm.tensp_id = prod.tensp_id ? Number(prod.tensp_id) : null
  editForm.ten_san_pham_vn = prod.ten_san_pham_vn || ''
  editForm.ten_san_pham_en = prod.ten_san_pham_en || ''
  editForm.ky_hieu = prod.ky_hieu || ''
  editForm.nhanhieu = prod.nhanhieu || ''
  editForm.ma_hs = prod.ma_hs || ''
  editForm.hsx_id = prod.hsx_id ? Number(prod.hsx_id) : null
  editForm.hang_san_xuat_vn = prod.hang_san_xuat_vn || ''
  editForm.hang_san_xuat_en = prod.hang_san_xuat_en || ''
  editForm.phuong_thuc_chung_nhan = String(prod.phuong_thuc_chung_nhan || '3')
  editForm.nguon_goc_nhap_khau_sxtn = prod.nguon_goc_nhap_khau_sxtn || 'Nhập khẩu'
  editForm.ma_loai_hinh_s = prod.ma_loai_hinh_s || 'A'
  editForm.ma_nhom_san_pham_ppp = prod.ma_nhom_san_pham_ppp || ''
  editForm.ma_nguon_goc_tl = prod.ma_nguon_goc_tl || ''
  editForm.qcvn_list = (prod.qcvns || []).length
    ? prod.qcvns.map((q) => q.qcvn_code)
    : splitQcvnSafe(prod.quy_chuan_ky_thuat)
  editForm.ghi_chu_qcvn = prod.ghi_chu_qcvn || ''
  editForm.thong_tin_bo_sung = prod.thong_tin_bo_sung || ''
  editForm.cap_gcn = Boolean(prod.cap_gcn)
  editForm.cap_tbp = Boolean(prod.cap_tbp)
  editForm.apply_factories_all = false
  editForm.apply_hsx_all = false

  editForm.factories = (prod.factories || []).map((f) => ({
    chung_chi_id: f.chung_chi_id ? Number(f.chung_chi_id) : null,
    nha_may_san_xuat: f.nha_may_san_xuat || '',
    dia_chi_noi_san_xuat: f.dia_chi_noi_san_xuat || '',
    so_gcn_iso_pt1: f.so_gcn_iso_pt1 || '',
    ngay_cap_iso_pt1: f.ngay_cap_iso_pt1 || '',
    ngay_het_han_iso_pt1: f.ngay_het_han_iso_pt1 || '',
    to_chuc_cap_iso_pt1: f.to_chuc_cap_iso_pt1 || '',
    loai_chung_chi: f.loai_chung_chi || '',
  }))

  editForm.test_reports = (prod.test_reports || []).map((t) => ({
    dvdk_id: t.dvdk_id ? Number(t.dvdk_id) : null,
    ten_don_vi_do_kiem_vn: t.ten_don_vi_do_kiem_vn || '',
    ten_don_vi_do_kiem_en: t.ten_don_vi_do_kiem_en || '',
    nguon_goc_sp_mau: t.nguon_goc_sp_mau || '',
    serial_mau_san_pham_do_kiem: t.serial_mau_san_pham_do_kiem || '',
    so_ket_qua_do_kiem: t.so_ket_qua_do_kiem || '',
    ngay_cap_ket_qua_do: t.ngay_cap_ket_qua_do || '',
  }))

  const lot = prod.pt7_lot || {}
  editForm.pt7_lot = {
    so_dang_ky_ktcl_pt7: lot.so_dang_ky_ktcl_pt7 || '',
    ngay_xac_nhan_dang_ky_ktcl_pt7: lot.ngay_xac_nhan_dang_ky_ktcl_pt7 || '',
    so_luong_sp_cua_lo_hang_pt7: lot.so_luong_sp_cua_lo_hang_pt7 ?? '',
    ghi_chu_thong_tin_lo_hang_pt7: lot.ghi_chu_thong_tin_lo_hang_pt7 || '',
    docs: (lot.docs || []).map((doc) => ({
      doc_type: doc.doc_type || 'TKHQ',
      so_chung_tu: doc.so_chung_tu || '',
      ngay_chung_tu: doc.ngay_chung_tu || '',
    })),
  }

  quickPickIsoId.value = null
  quickPickLabId.value = null
  quickPickTtbs.value = ''
  editProdDialog.value = true
}

function onSelectEditHsx(hsxId) {
  const m = catalogs.manufacturers.find((x) => Number(x.id) === Number(hsxId))
  if (!m) return
  editForm.hang_san_xuat_vn = m.hang_san_xuat_vn || ''
  editForm.hang_san_xuat_en = m.hang_san_xuat_en || ''
}

function addFactoryFromIso() {
  const iso = catalogs.iso_certificates.find((x) => Number(x.id) === Number(quickPickIsoId.value))
  if (!iso) return
  editForm.factories.push({
    chung_chi_id: iso.id,
    nha_may_san_xuat: iso.nha_may_san_xuat || '',
    dia_chi_noi_san_xuat: iso.dia_chi_noi_san_xuat || '',
    so_gcn_iso_pt1: iso.so_gcn_iso_pt1 || '',
    ngay_cap_iso_pt1: iso.ngay_cap_iso_pt1 || '',
    ngay_het_han_iso_pt1: iso.ngay_het_han_iso_pt1 || '',
    to_chuc_cap_iso_pt1: iso.to_chuc_cap_iso_pt1 || '',
    loai_chung_chi: iso.loai_chung_chi || '',
  })
  quickPickIsoId.value = null
}

function addEmptyFactory() {
  editForm.factories.push({
    chung_chi_id: null,
    nha_may_san_xuat: '',
    dia_chi_noi_san_xuat: '',
    so_gcn_iso_pt1: '',
    ngay_cap_iso_pt1: '',
    ngay_het_han_iso_pt1: '',
    to_chuc_cap_iso_pt1: '',
    loai_chung_chi: 'ISO 9001',
  })
}

function addTestReportFromLab() {
  const lab = catalogs.labs.find((x) => Number(x.id) === Number(quickPickLabId.value))
  if (!lab) return
  editForm.test_reports.push({
    dvdk_id: lab.id,
    ten_don_vi_do_kiem_vn: lab.ten_don_vi_do_kiem_vn || '',
    ten_don_vi_do_kiem_en: lab.ten_don_vi_do_kiem_en || '',
    nguon_goc_sp_mau: '',
    serial_mau_san_pham_do_kiem: '',
    so_ket_qua_do_kiem: '',
    ngay_cap_ket_qua_do: '',
  })
  quickPickLabId.value = null
}

function addEmptyTestReport() {
  editForm.test_reports.push({
    dvdk_id: null,
    ten_don_vi_do_kiem_vn: '',
    ten_don_vi_do_kiem_en: '',
    nguon_goc_sp_mau: '',
    serial_mau_san_pham_do_kiem: '',
    so_ket_qua_do_kiem: '',
    ngay_cap_ket_qua_do: '',
  })
}

function addPt7Doc(type = 'TKHQ') {
  editForm.pt7_lot.docs.push({ doc_type: type, so_chung_tu: '', ngay_chung_tu: '' })
}

function appendEditTtbs() {
  if (!quickPickTtbs.value) return
  editForm.thong_tin_bo_sung = editForm.thong_tin_bo_sung
    ? `${editForm.thong_tin_bo_sung}; ${quickPickTtbs.value}`
    : quickPickTtbs.value
  quickPickTtbs.value = ''
}

async function saveEditProduct() {
  if (editHsInvalid.value) {
    toast.add({ severity: 'warn', summary: 'Mã HS không hợp lệ', detail: 'Mã HS phải đúng định dạng XXXX.XX.XX', life: 4000 })
    return
  }
  editProdSaving.value = true
  try {
    const payload = {
      ...editForm,
      pt7_lot: editForm.phuong_thuc_chung_nhan === '7' ? editForm.pt7_lot : null,
    }
    const res = await http.put(`/dossiers/${dossierId.value}/products/${editProdId.value}`, payload)
    toast.add({ severity: 'success', summary: 'Đã lưu sản phẩm', detail: res.message, life: 3500 })
    editProdDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu sản phẩm', detail: err.message, life: 5000 })
  } finally {
    editProdSaving.value = false
  }
}

// Copy Product
function openCopyProduct(prod) {
  copySource.value = prod
  copyKyHieu.value = ''
  copyDialog.value = true
}

async function submitCopyProduct() {
  if (!copySource.value || !copyKyHieu.value.trim()) return
  copySaving.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/products/${copySource.value.id}/copy`, {
      ds_ky_hieu: copyKyHieu.value,
    })
    toast.add({ severity: 'success', summary: 'Đã nhân bản', detail: res.message, life: 3500 })
    copyDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi nhân bản', detail: err.message, life: 4500 })
  } finally {
    copySaving.value = false
  }
}

function confirmDeleteProduct(prod) {
  confirm.require({
    message: `Xóa sản phẩm "${prod.ten_san_pham_vn} (${prod.ky_hieu})" khỏi hồ sơ?`,
    header: 'Xác nhận xóa sản phẩm',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Xóa',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.delete(`/dossiers/${dossierId.value}/products/${prod.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: res.message, life: 3000 })
        await loadDossier()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Không thể xóa', detail: err.message, life: 4500 })
      }
    },
  })
}

// Comments CRUD
async function submitComment(type) {
  const y_kien = type === 1 ? newExternalText.value.trim() : newInternalText.value.trim()
  const ghi_chu = type === 1 ? newExternalNote.value.trim() : newInternalNote.value.trim()
  if (!y_kien) return
  savingComment.value = true
  try {
    const res = await http.post(`/dossiers/${dossierId.value}/comments`, {
      trang_thai_xl: type,
      y_kien,
      ghi_chu,
    })
    toast.add({ severity: 'success', summary: 'Đã gửi', detail: res.message, life: 2500 })
    if (type === 1) {
      newExternalText.value = ''
      newExternalNote.value = ''
    } else {
      newInternalText.value = ''
      newInternalNote.value = ''
    }
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể gửi ý kiến', detail: err.message, life: 4000 })
  } finally {
    savingComment.value = false
  }
}

function openEditComment(c) {
  editCommentForm.id = c.id
  editCommentForm.y_kien = c.y_kien || ''
  editCommentForm.ghi_chu = c.ghi_chu || ''
  editCommentDialog.value = true
}

async function saveEditComment() {
  if (!editCommentForm.y_kien.trim()) return
  savingComment.value = true
  try {
    const res = await http.put(`/dossiers/${dossierId.value}/comments/${editCommentForm.id}`, {
      y_kien: editCommentForm.y_kien,
      ghi_chu: editCommentForm.ghi_chu,
    })
    toast.add({ severity: 'success', summary: 'Đã sửa ý kiến', detail: res.message, life: 2500 })
    editCommentDialog.value = false
    await loadDossier()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể sửa', detail: err.message, life: 4000 })
  } finally {
    savingComment.value = false
  }
}

function confirmDeleteComment(c) {
  confirm.require({
    message: 'Xóa ý kiến này?',
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Xóa',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.delete(`/dossiers/${dossierId.value}/comments/${c.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: res.message, life: 2500 })
        await loadDossier()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Không thể xóa', detail: err.message, life: 4000 })
      }
    },
  })
}

function isoOptionLabel(iso) {
  const days = iso.so_ngay_con_lai !== null && iso.so_ngay_con_lai !== undefined ? Number(iso.so_ngay_con_lai) : null
  const warn = days !== null ? (days < 0 ? ' [HẾT HẠN]' : days <= 50 ? ` [Còn ${days} ngày]` : '') : ''
  return `${iso.so_gcn_iso_pt1 || 'Chưa có số'} — ${iso.nha_may_san_xuat || ''}${warn}`
}

let syncTimer = null
function silentRefreshIfIdle() {
  if (document.visibilityState !== 'visible') return
  if (editProdDialog.value || addProdDialog.value || copyDialog.value || dnDialog.value || comboDialog.value) return
  loadDossier(true)
}

watch(() => route.params.id, () => loadDossier(false))
onMounted(() => {
  loadDossier(false)
  window.addEventListener('focus', silentRefreshIfIdle)
  syncTimer = setInterval(silentRefreshIfIdle, 20000)
})
onBeforeUnmount(() => {
  window.removeEventListener('focus', silentRefreshIfIdle)
  if (syncTimer) clearInterval(syncTimer)
})
</script>

<template>
  <div class="space-y-4">
    <!-- Top Bar -->
    <div class="bg-white border border-slate-200 rounded-lg p-3.5 flex flex-wrap items-start justify-between gap-3">
      <div class="space-y-1">
        <div class="flex flex-wrap items-center gap-2">
          <Button
            icon="pi pi-arrow-left"
            severity="secondary"
            text
            rounded
            size="small"
            title="Quay lại danh sách"
            @click="router.push({ name: 'dossiers' })"
          />
          <h1 class="text-slate-900">Hồ sơ {{ dossier?.so_ho_so || `#${dossierId}` }}</h1>
          <Tag v-if="dossier?.ma_i" :value="`Miền ${dossier.ma_i}`" severity="secondary" />
          <Tag v-if="dossier?.is_online_submission" value="Nộp Online" severity="info" />
          <Tag
            v-if="dossier?.hinhthuc_combo && dossier.hinhthuc_combo !== 'Không Combo'"
            :value="dossier.hinhthuc_combo"
            severity="warn"
          />
          <Tag v-if="dossier?.deadline" :value="`Hạn XL: ${dossier.deadline}`" severity="info" />
        </div>
        <div v-if="dossier" class="text-slate-600 pl-9">
          {{ dossier.don_vi_de_nghi_cnhq_vn }} (MST: {{ dossier.ma_so_dn || '-' }}) ·
          Ngày ĐK: {{ dossier.ngay_dang_ky || '-' }} ·
          NXL: {{ dossier.nguoi_xu_ly || 'Chưa phân công' }} ·
          NTĐ: {{ dossier.nguoi_tham_dinh || '-' }}
        </div>
      </div>

      <div class="flex flex-wrap items-center gap-1.5">
        <Button
          v-if="canReceiveDossier"
          v-permission="'dossier.receive'"
          label="Tiếp nhận chính thức"
          icon="pi pi-check-circle"
          severity="success"
          size="small"
          @click="confirmReceive"
        />
        <Button
          v-if="canReturnOnline"
          v-permission="'dossier.receive'"
          label="Trả lại KH bổ sung (Email)"
          icon="pi pi-reply"
          severity="warn"
          outlined
          size="small"
          @click="openReturnOnlineDialog"
        />
        <Button
          v-permission="['dossier.set_combo', 'dossier.receive', 'dossier.create']"
          label="Combo"
          icon="pi pi-sliders-h"
          severity="secondary"
          outlined
          size="small"
          :disabled="!canChangeCombo"
          :title="canChangeCombo ? 'Thay đổi hình thức & thu tiền Combo' : 'Hồ sơ đã hoàn tất, không thể thay đổi hình thức Combo'"
          @click="openCombo"
        />
        <Button
          v-permission="'dossier.edit_detail'"
          label="Tính lại PPP/TL"
          icon="pi pi-calculator"
          severity="secondary"
          outlined
          size="small"
          :disabled="!canEditDetail"
          :loading="recalculating"
          @click="recalculateCodes"
        />
        <Button
          v-permission="'dossier.export_receipt'"
          label="Xuất Phiếu nhận (.docx)"
          icon="pi pi-file-word"
          severity="info"
          outlined
          size="small"
          :loading="exportingReceipt"
          @click="exportReceipt"
        />
        <Button
          v-permission="'dossier.edit_detail'"
          label="Thêm sản phẩm"
          icon="pi pi-plus"
          size="small"
          :disabled="!canEditDetail"
          @click="openAddProduct"
        />
      </div>
    </div>

    <!-- Thông báo tiếp nhận hồ sơ Online -->
    <Message v-if="dossier?.is_online_submission && canReturnOnline" severity="info" :closable="false">
      Hồ sơ do khách hàng nộp trực tuyến (<strong>KH đăng ký mới</strong>), kèm <strong>{{ attachments.length }}</strong> tài liệu đính kèm ({{ formatFileSize(attachmentsTotalBytes) }}).
      Vui lòng kiểm tra kỹ ở tab <strong>Tệp đính kèm Online</strong>, sau đó bấm <strong>Tiếp nhận chính thức</strong> để cấp số hồ sơ hoặc <strong>Trả lại KH bổ sung (Email)</strong> nếu thiếu chứng từ.
    </Message>
    <Message v-else-if="dossier?.is_online_submission && isPendingCustomerSupplement" severity="warn" :closable="false">
      Hồ sơ đang <strong>Chờ bổ sung hồ sơ</strong> từ khách hàng. Nội dung đã yêu cầu: {{ dossier.online_return_reason || 'Chưa ghi rõ' }}
    </Message>

    <!-- Thanh Quy trình xử lý cấp Hồ sơ (Phân công, Gia hạn, Luân chuyển, PĐG/ĐXPD, Dừng/Khôi phục) -->
    <WorkflowActionBar
      v-if="dossier"
      :dossier="dossier"
      :products="products"
      @updated="loadDossier"
    />

    <!-- Main Tabs -->
    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <Tabs v-model:value="activeTab">
        <TabList>
          <Tab value="0">Thông tin chung & Doanh nghiệp</Tab>
          <Tab value="1">Sản phẩm & Kỹ thuật 1-N ({{ products.length }})</Tab>
          <Tab value="4">Đợt phê duyệt & Chuyển bước ({{ batches.length }})</Tab>
          <Tab value="6">Báo giá, TBP & Xuất GCN</Tab>
          <Tab value="5">Đoàn đánh giá & Lấy mẫu PT7</Tab>
          <Tab value="2">Ý kiến nội bộ & Trao đổi DN ({{ commentsInternal.length + commentsExternal.length }})</Tab>
          <Tab value="3">Lịch sử trạng thái ({{ history.length }})</Tab>
          <Tab v-if="dossier?.is_online_submission || attachments.length > 0" value="7">
            Tệp đính kèm Online ({{ attachments.length }})
          </Tab>
        </TabList>

        <TabPanels>
          <!-- TAB 0: THÔNG TIN CHUNG & DOANH NGHIỆP -->
          <TabPanel value="0">
            <form class="space-y-4 pt-2" @submit.prevent="saveGeneral">
              <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                <div class="space-y-1">
                  <label class="block text-slate-600">Hình thức nộp HS</label>
                  <Select v-model="generalForm.hinh_thuc_nop_hs" :options="nopOptions" class="w-full" />
                </div>
                <div class="space-y-1">
                  <label class="block text-slate-600">Loại hình ĐN CNHQ</label>
                  <Select v-model="generalForm.loaihinh_dn_cnhq" :options="loaiHinhOptions" class="w-full" />
                </div>
                <div class="space-y-1">
                  <label class="block text-slate-600">Trả kết quả tại</label>
                  <Select v-model="generalForm.tra_kq_tai" :options="traTaiOptions" class="w-full" />
                </div>
                <div class="space-y-1">
                  <label class="block text-slate-600">Hình thức trả KQ</label>
                  <Select v-model="generalForm.hinh_thuc_tra" :options="htTraOptions" class="w-full" />
                </div>
              </div>

              <!-- Thông tin Combo (tùy chọn) -->
              <div
                v-if="dossier?.hinhthuc_combo && dossier.hinhthuc_combo !== 'Không Combo'"
                class="rounded-lg border border-amber-200 bg-amber-50/50 p-3 space-y-2.5"
              >
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <span class="font-medium text-amber-900">
                    Thông tin Hợp đồng &amp; Thu tiền trước ({{ dossier.hinhthuc_combo }} — tùy chọn)
                  </span>
                  <Button
                    v-if="canChangeCombo"
                    v-permission="['dossier.set_combo', 'dossier.receive', 'dossier.create']"
                    type="button"
                    label="Đổi hình thức Combo"
                    icon="pi pi-sliders-h"
                    text
                    size="small"
                    @click="openCombo"
                  />
                </div>
                <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                  <div class="space-y-1">
                    <label class="block text-slate-600">Số hợp đồng Combo</label>
                    <InputText v-model="generalForm.combo_hd" placeholder="VD: 12/HĐ-COMBO..." class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Số tiền đã thu (VNĐ)</label>
                    <InputNumber v-model="generalForm.combo_dg" :min="0" fluid placeholder="0" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Số hóa đơn / Chứng từ thu</label>
                    <InputText v-model="generalForm.combo_so_hoa_don" placeholder="Số HĐ (nếu có)..." class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Ngày thu tiền</label>
                    <InputText v-model="generalForm.combo_ngay_thu" type="date" class="w-full" />
                  </div>
                </div>
              </div>

              <!-- DN Block -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-3">
                <div class="flex items-center justify-between border-b border-slate-100 pb-2">
                  <h3 class="text-slate-800">Thông tin Doanh nghiệp, Đơn vị báo phí & Người liên hệ</h3>
                  <Button
                    v-permission="'dossier.edit_detail'"
                    type="button"
                    label="Chọn lại DN từ Danh mục"
                    icon="pi pi-building"
                    severity="secondary"
                    outlined
                    size="small"
                    :disabled="!canEditDetail"
                    @click="openDnPicker"
                  />
                </div>
                <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Đơn vị đề nghị CNHQ (VN) *</label>
                    <InputText v-model="generalForm.don_vi_de_nghi_cnhq_vn" class="w-full" required />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Mã số doanh nghiệp / MST</label>
                    <InputText v-model="generalForm.ma_so_dn" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Quy mô nhân sự DN (PT3 không ISO)</label>
                    <Select
                      v-model="generalForm.quymo"
                      :options="quymoOptions"
                      :option-label="(o) => `${o.quymo} nhân sự (${Number(o.dongia || 0) > 0 ? Number(o.dongia).toLocaleString('vi-VN') + ' đ' : 'Thỏa thuận'})`"
                      option-value="quymo"
                      placeholder="Chọn bậc quy mô nhân sự..."
                      show-clear
                      class="w-full"
                    />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Đơn vị đề nghị CNHQ (EN)</label>
                    <InputText v-model="generalForm.don_vi_de_nghi_cnhq_en" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Email nhận hóa đơn</label>
                    <InputText v-model="generalForm.email_nhan_hoa_don" class="w-full" />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Địa chỉ ĐKKD (VN)</label>
                    <InputText v-model="generalForm.dia_chi_dang_ky_kinh_doanh" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Địa chỉ ĐKKD (EN)</label>
                    <InputText v-model="generalForm.dia_chi_en" class="w-full" />
                  </div>

                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Tên Đơn vị báo phí</label>
                    <InputText v-model="generalForm.ten_don_vi_bao_phi" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">MST Đơn vị báo phí</label>
                    <InputText v-model="generalForm.ma_so_dn_bao_phi" class="w-full" />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Địa chỉ ĐVBP</label>
                    <InputText v-model="generalForm.dia_chi_dkkd_don_vi_bao_phi" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Email ĐVBP</label>
                    <InputText v-model="generalForm.email_dvbp" class="w-full" />
                  </div>

                  <div class="space-y-1">
                    <label class="block text-slate-600">Người liên hệ</label>
                    <InputText v-model="generalForm.nguoi_lien_he" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Số điện thoại</label>
                    <InputText v-model="generalForm.so_dien_thoai" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Email NLH / CCCD</label>
                    <div class="grid grid-cols-2 gap-1.5">
                      <InputText v-model="generalForm.email_nlh" placeholder="Email" class="w-full" />
                      <InputText v-model="generalForm.cccd" placeholder="CCCD" class="w-full" />
                    </div>
                  </div>
                </div>
              </div>

              <!-- Thành phần hồ sơ (hsgom) cho Phiếu tiếp nhận -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-2.5">
                <h3 class="text-slate-800 border-b border-slate-100 pb-1.5">
                  Thành phần hồ sơ tiếp nhận (dùng để tích mục tự động khi xuất Phiếu nhận .docx)
                </h3>
                <div class="grid grid-cols-1 md:grid-cols-2 gap-2">
                  <label
                    v-for="opt in hsgomOptions"
                    :key="opt"
                    class="flex items-start gap-2 text-slate-700 cursor-pointer"
                  >
                    <Checkbox v-model="generalForm.hsgom" :value="opt" />
                    <span>{{ opt }}</span>
                  </label>
                </div>
              </div>

              <div class="space-y-1">
                <label class="block text-slate-600">Ghi chú hồ sơ</label>
                <Textarea v-model="generalForm.ghichu" rows="2" class="w-full" />
              </div>

              <div class="flex justify-end">
                <Button
                  v-permission="'dossier.edit_detail'"
                  type="submit"
                  label="Lưu thông tin chung"
                  icon="pi pi-save"
                  size="small"
                  :disabled="!canEditDetail"
                  :loading="savingGeneral"
                />
              </div>
            </form>
          </TabPanel>

          <!-- TAB 1: DANH SÁCH SẢN PHẨM & CHỈNH SỬA 1-N -->
          <TabPanel value="1">
            <div class="pt-2">
              <DataTable :value="products" :loading="loading" striped-rows size="small" responsive-layout="scroll">
                <template #empty>
                  <div class="text-center py-6 text-slate-500">Hồ sơ chưa có sản phẩm.</div>
                </template>
                <Column header="STT" field="stt" style="width: 55px" />
                <Column header="Sản phẩm & Ký hiệu" style="min-width: 240px">
                  <template #body="{ data }">
                    <div class="text-slate-900">{{ data.ten_san_pham_vn }}</div>
                    <div class="text-slate-500">
                      Ký hiệu: {{ data.ky_hieu }}
                      <span v-if="data.nhanhieu"> · Nhãn hiệu: {{ data.nhanhieu }}</span>
                    </div>
                    <div v-if="data.ma_hs" class="text-slate-500">Mã HS: {{ data.ma_hs }}</div>
                  </template>
                </Column>
                <Column header="PT / Nguồn gốc" style="min-width: 120px">
                  <template #body="{ data }">
                    <div>PT{{ data.phuong_thuc_chung_nhan }} · {{ data.ma_loai_hinh_s }}</div>
                    <div class="text-slate-500">{{ data.nguon_goc_nhap_khau_sxtn || '-' }}</div>
                  </template>
                </Column>
                <Column header="Quy chuẩn (QCVN)" style="min-width: 190px">
                  <template #body="{ data }">
                    <div class="text-slate-700">{{ data.quy_chuan_ky_thuat || '-' }}</div>
                  </template>
                </Column>
                <Column header="Chi tiết 1-N" style="min-width: 150px">
                  <template #body="{ data }">
                    <div>Nhà máy/ISO: {{ (data.factories || []).length }}</div>
                    <div>KQ đo kiểm: {{ (data.test_reports || []).length }}</div>
                    <div v-if="data.phuong_thuc_chung_nhan === '7'">
                      Chứng từ PT7: {{ (data.pt7_lot?.docs || []).length }}
                    </div>
                  </template>
                </Column>
                <Column header="Mã số / GCN" style="min-width: 165px">
                  <template #body="{ data }">
                    <div class="text-slate-600">
                      PPP: {{ data.ma_nhom_san_pham_ppp || '-' }} · TL: {{ data.ma_nguon_goc_tl || '-' }}
                    </div>
                    <div v-if="data.certificate?.so_gcn">
                      <Tag
                        :value="data.certificate.so_gcn"
                        :severity="Number(data.certificate.is_temp_gcn) === 0 ? 'success' : 'secondary'"
                      />
                    </div>
                  </template>
                </Column>
                <Column header="Trạng thái" style="min-width: 135px">
                  <template #body="{ data }">
                    <Tag :value="data.trang_thai || '-'" severity="info" />
                  </template>
                </Column>
                <Column header="Thao tác" style="min-width: 155px">
                  <template #body="{ data }">
                    <div class="flex items-center gap-1">
                      <Button
                        v-permission="'dossier.edit_detail'"
                        icon="pi pi-pencil"
                        label="Chi tiết / Sửa"
                        size="small"
                        outlined
                        :disabled="!canEditDetail"
                        :title="canEditDetail ? 'Sửa chi tiết sản phẩm' : editLockReason"
                        @click="openEditProduct(data)"
                      />
                      <Button
                        v-permission="'dossier.edit_detail'"
                        icon="pi pi-copy"
                        severity="secondary"
                        text
                        rounded
                        size="small"
                        :disabled="!canEditDetail"
                        :title="canEditDetail ? 'Nhân bản sản phẩm sang ký hiệu mới' : editLockReason"
                        @click="openCopyProduct(data)"
                      />
                      <Button
                        v-permission="'dossier.edit_detail'"
                        icon="pi pi-trash"
                        severity="danger"
                        text
                        rounded
                        size="small"
                        :disabled="!canEditDetail"
                        :title="canEditDetail ? 'Xóa sản phẩm' : editLockReason"
                        @click="confirmDeleteProduct(data)"
                      />
                    </div>
                  </template>
                </Column>
              </DataTable>
            </div>
          </TabPanel>

          <!-- TAB 4: ĐỢT PHÊ DUYỆT & CHUYỂN BƯỚC -->
          <TabPanel value="4">
            <BatchWorkflowPanel
              v-if="dossier"
              :dossier="dossier"
              :products="products"
              :batches="batches"
              :fee-notices="feeNotices"
              :quymo-options="quymoOptions"
              @updated="loadDossier"
            />
          </TabPanel>

          <!-- TAB 6: BÁO GIÁ, TBP & XUẤT GCN -->
          <TabPanel value="6">
            <BillingCertificatesPanel
              v-if="dossier"
              :dossier="dossier"
              :products="products"
              :batches="batches"
              :quymo-options="quymoOptions"
              @updated="loadDossier"
            />
          </TabPanel>

          <!-- TAB 5: ĐOÀN ĐÁNH GIÁ & LẤY MẪU PT7 -->
          <TabPanel value="5">
            <EvaluationSamplingPanel
              v-if="dossier"
              :dossier="dossier"
              :products="products"
              @updated="loadDossier"
            />
          </TabPanel>

          <!-- TAB 2: Ý KIẾN NỘI BỘ & TRAO ĐỔI DN -->
          <TabPanel value="2">
            <div class="grid grid-cols-1 lg:grid-cols-2 gap-4 pt-2">
              <!-- Ý kiến nội bộ -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-3">
                <h3 class="text-slate-800 border-b border-slate-100 pb-2">Ý kiến xử lý nội bộ</h3>
                <div v-permission="'comment.internal.create'" class="space-y-2 bg-slate-50 p-2.5 rounded border border-slate-200">
                  <Textarea v-model="newInternalText" rows="2" placeholder="Nhập ý kiến xử lý nội bộ..." class="w-full" />
                  <div class="flex gap-2">
                    <InputText v-model="newInternalNote" placeholder="Ghi chú ngắn (tùy chọn)" class="w-full" />
                    <Button
                      label="Gửi"
                      icon="pi pi-send"
                      size="small"
                      :loading="savingComment"
                      :disabled="!newInternalText.trim()"
                      @click="submitComment(0)"
                    />
                  </div>
                </div>
                <div v-if="commentsInternal.length === 0" class="text-slate-400 text-center py-4">
                  Chưa có ý kiến nội bộ nào.
                </div>
                <div v-else class="space-y-2 max-h-96 overflow-y-auto">
                  <div
                    v-for="c in commentsInternal"
                    :key="c.id"
                    class="border border-slate-200 rounded p-2.5 bg-white space-y-1"
                  >
                    <div class="flex items-center justify-between text-slate-500">
                      <span>{{ c.nguoi_y_kien }} · {{ c.created }}</span>
                      <div v-if="canEditOrDeleteComment(c)" class="flex items-center gap-1">
                        <Button
                          v-permission="'comment.internal.edit'"
                          icon="pi pi-pencil"
                          text
                          rounded
                          size="small"
                          @click="openEditComment(c)"
                        />
                        <Button
                          v-permission="'comment.internal.delete'"
                          icon="pi pi-trash"
                          severity="danger"
                          text
                          rounded
                          size="small"
                          @click="confirmDeleteComment(c)"
                        />
                      </div>
                    </div>
                    <div class="text-slate-800 whitespace-pre-wrap">{{ c.y_kien }}</div>
                    <div v-if="c.ghi_chu" class="text-slate-500">Ghi chú: {{ c.ghi_chu }}</div>
                  </div>
                </div>
              </div>

              <!-- Trao đổi Doanh nghiệp -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-3">
                <h3 class="text-slate-800 border-b border-slate-100 pb-2">Trao đổi với Doanh nghiệp</h3>
                <div v-permission="'comment.external.create'" class="space-y-2 bg-sky-50/50 p-2.5 rounded border border-sky-200">
                  <Textarea v-model="newExternalText" rows="2" placeholder="Nhập nội dung trao đổi / yêu cầu bổ sung hồ sơ..." class="w-full" />
                  <div class="flex gap-2">
                    <InputText v-model="newExternalNote" placeholder="Ghi chú (tùy chọn)" class="w-full" />
                    <Button
                      label="Gửi"
                      icon="pi pi-send"
                      severity="info"
                      size="small"
                      :loading="savingComment"
                      :disabled="!newExternalText.trim()"
                      @click="submitComment(1)"
                    />
                  </div>
                </div>
                <div v-if="commentsExternal.length === 0" class="text-slate-400 text-center py-4">
                  Chưa có trao đổi nào với doanh nghiệp.
                </div>
                <div v-else class="space-y-2 max-h-96 overflow-y-auto">
                  <div
                    v-for="c in commentsExternal"
                    :key="c.id"
                    class="border border-sky-200 rounded p-2.5 bg-white space-y-1"
                  >
                    <div class="flex items-center justify-between text-slate-500">
                      <span>{{ c.nguoi_y_kien }} · {{ c.created }}</span>
                      <div v-if="canEditOrDeleteComment(c)" class="flex items-center gap-1">
                        <Button
                          v-permission="'comment.external.edit'"
                          icon="pi pi-pencil"
                          text
                          rounded
                          size="small"
                          @click="openEditComment(c)"
                        />
                        <Button
                          v-permission="'comment.external.delete'"
                          icon="pi pi-trash"
                          severity="danger"
                          text
                          rounded
                          size="small"
                          @click="confirmDeleteComment(c)"
                        />
                      </div>
                    </div>
                    <div class="text-slate-800 whitespace-pre-wrap">{{ c.y_kien }}</div>
                    <div v-if="c.ghi_chu" class="text-slate-500">Ghi chú: {{ c.ghi_chu }}</div>
                  </div>
                </div>
              </div>
            </div>
          </TabPanel>

          <!-- TAB 3: LỊCH SỬ TRẠNG THÁI -->
          <TabPanel value="3">
            <div class="pt-2">
              <DataTable :value="history" paginator :rows="15" size="small" striped-rows responsive-layout="scroll">
                <template #empty>
                  <div class="text-center py-6 text-slate-500">Chưa có lịch sử chuyển trạng thái.</div>
                </template>
                <Column header="Thời gian" field="created_at" style="width: 165px" />
                <Column header="Hành động" field="action" style="width: 140px" />
                <Column header="Từ trạng thái" field="from_status" />
                <Column header="Sang trạng thái" field="to_status" />
                <Column header="Người thực hiện" field="actor_name" />
                <Column header="Ghi chú / Lý do" field="reason" />
              </DataTable>
            </div>
          </TabPanel>

          <!-- TAB 7: TỆP ĐÍNH KÈM ONLINE -->
          <TabPanel v-if="dossier?.is_online_submission || attachments.length > 0" value="7">
            <div class="pt-2 space-y-3">
              <div class="flex flex-wrap items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded-lg px-3 py-2">
                <div class="text-slate-700">
                  Tổng dung lượng đính kèm:
                  <strong>{{ formatFileSize(attachmentsTotalBytes) }}</strong>
                  / {{ formatFileSize(attachmentsMaxBytes) }}
                  ({{ attachments.length }} tệp)
                </div>
                <div class="text-xs text-slate-500">
                  Chỉ chấp nhận JPG, PNG, PDF, DOCX, XLSX (không nhận tệp chứa Macro / định dạng cũ)
                </div>
              </div>

              <DataTable :value="attachments" stripedRows responsiveLayout="scroll">
                <Column header="STT" style="width: 60px">
                  <template #body="{ index }">{{ index + 1 }}</template>
                </Column>
                <Column field="original_name" header="Tên tài liệu" />
                <Column header="Định dạng" style="width: 100px">
                  <template #body="{ data }">
                    <Tag :value="String(data.file_ext || '').toUpperCase()" severity="info" />
                  </template>
                </Column>
                <Column header="Dung lượng" style="width: 120px">
                  <template #body="{ data }">{{ formatFileSize(data.file_size) }}</template>
                </Column>
                <Column header="Nơi lưu trữ" style="width: 120px">
                  <template #body="{ data }">
                    <Tag
                      :value="data.storage_driver === 'nas' ? 'NAS' : 'Hosting'"
                      :severity="data.storage_driver === 'nas' ? 'warn' : 'secondary'"
                    />
                  </template>
                </Column>
                <Column field="created_at" header="Thời gian tải lên" style="width: 170px" />
                <Column header="Thao tác" style="width: 120px">
                  <template #body="{ data }">
                    <Button
                      label="Tải xuống"
                      icon="pi pi-download"
                      text
                      size="small"
                      @click="downloadAttachment(data)"
                    />
                  </template>
                </Column>
                <template #empty>
                  <div class="text-center py-4 text-slate-400">Chưa có tệp đính kèm nào.</div>
                </template>
              </DataTable>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>

    <!-- DIALOG: CHỈNH SỬA CHI TIẾT SẢN PHẨM & 4 BẢNG CON 1-N -->
    <Dialog
      v-model:visible="editProdDialog"
      header="Chỉnh sửa chi tiết Sản phẩm & Thông số kỹ thuật 1-N"
      modal
      maximizable
      :style="{ width: '92vw', maxWidth: '1160px' }"
    >
      <div class="space-y-4">
        <!-- 1. Thông tin cơ bản -->
        <div class="border border-slate-200 rounded-lg p-3 space-y-2.5">
          <h4 class="text-slate-800 border-b border-slate-100 pb-1.5">1. Thông tin sản phẩm & Mã số chứng nhận</h4>
          <div class="grid grid-cols-1 md:grid-cols-4 gap-2.5">
            <div class="space-y-1 md:col-span-2">
              <label class="block text-slate-600">Tên sản phẩm (VN) *</label>
              <InputText v-model="editForm.ten_san_pham_vn" class="w-full" />
            </div>
            <div class="space-y-1 md:col-span-2">
              <label class="block text-slate-600">Tên sản phẩm (EN)</label>
              <InputText v-model="editForm.ten_san_pham_en" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Ký hiệu *</label>
              <InputText v-model="editForm.ky_hieu" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Nhãn hiệu</label>
              <InputText v-model="editForm.nhanhieu" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Mã HS (XXXX.XX.XX)</label>
              <InputText v-model="editForm.ma_hs" class="w-full" :invalid="editHsInvalid" placeholder="8517.62.59" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Phương thức CN</label>
              <Select
                v-model="editForm.phuong_thuc_chung_nhan"
                :options="ptOptions"
                option-label="label"
                option-value="value"
                class="w-full"
              />
            </div>

            <div class="space-y-1 md:col-span-2">
              <label class="block text-slate-600">Chọn nhanh từ Danh mục Hãng sản xuất</label>
              <Select
                v-model="editForm.hsx_id"
                :options="catalogs.manufacturers"
                option-label="hang_san_xuat_vn"
                option-value="id"
                filter
                show-clear
                placeholder="Tìm hãng sản xuất..."
                class="w-full"
                @update:model-value="onSelectEditHsx"
              />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Hãng sản xuất (VN)</label>
              <InputText v-model="editForm.hang_san_xuat_vn" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Hãng sản xuất (EN)</label>
              <InputText v-model="editForm.hang_san_xuat_en" class="w-full" />
            </div>

            <div class="space-y-1">
              <label class="block text-slate-600">Nguồn gốc</label>
              <Select v-model="editForm.nguon_goc_nhap_khau_sxtn" :options="nguonGocOptions" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Mã S / PPP / TL</label>
              <div class="grid grid-cols-3 gap-1">
                <InputText v-model="editForm.ma_loai_hinh_s" placeholder="S" class="w-full" />
                <InputText v-model="editForm.ma_nhom_san_pham_ppp" placeholder="PPP (tự tính)" class="w-full" />
                <InputText v-model="editForm.ma_nguon_goc_tl" placeholder="TL (tự tính)" class="w-full" />
              </div>
            </div>
            <div class="space-y-1 md:col-span-2 flex items-end gap-5 pb-1.5">
              <label class="flex items-center gap-2 cursor-pointer">
                <Checkbox v-model="editForm.cap_gcn" :binary="true" />
                <span>Cấp GCN</span>
              </label>
              <label class="flex items-center gap-2 cursor-pointer">
                <Checkbox v-model="editForm.cap_tbp" :binary="true" />
                <span>Cấp Thông báo phí (TBP)</span>
              </label>
            </div>

            <div class="space-y-1 md:col-span-4">
              <label class="block text-slate-600">Quy chuẩn kỹ thuật áp dụng (QCVN)</label>
              <MultiSelect
                v-model="editForm.qcvn_list"
                :options="catalogs.qcvns"
                option-label="label"
                option-value="value"
                filter
                display="chip"
                placeholder="Chọn các QCVN áp dụng..."
                class="w-full"
              />
            </div>

            <div class="space-y-1 md:col-span-2">
              <label class="block text-slate-600">Thông tin bổ sung (TTBS)</label>
              <Textarea v-model="editForm.thong_tin_bo_sung" rows="2" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Chèn nhanh mẫu TTBS</label>
              <div class="flex gap-1">
                <Select
                  v-model="quickPickTtbs"
                  :options="catalogs.ttbs_templates"
                  option-label="label"
                  option-value="value"
                  filter
                  placeholder="Chọn TTBS..."
                  class="w-full"
                />
                <Button type="button" icon="pi pi-plus" severity="secondary" outlined size="small" @click="appendEditTtbs" />
              </div>
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Ghi chú QCVN (để trống để tự sinh TT29/TT36)</label>
              <Textarea v-model="editForm.ghi_chu_qcvn" rows="2" class="w-full" />
            </div>
          </div>
        </div>

        <!-- 2. Nhà máy & Chứng chỉ ISO (1-N) -->
        <div class="border border-slate-200 rounded-lg p-3 space-y-2.5">
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-1.5">
            <h4 class="text-slate-800">2. Nhà máy sản xuất & Chứng chỉ ISO (1-N)</h4>
            <div class="flex flex-wrap items-center gap-1.5">
              <Select
                v-model="quickPickIsoId"
                :options="catalogs.iso_certificates"
                :option-label="isoOptionLabel"
                option-value="id"
                filter
                placeholder="Chọn nhanh từ danh mục ISO..."
                class="w-72"
              />
              <Button
                type="button"
                label="Thêm từ ISO"
                icon="pi pi-plus"
                severity="secondary"
                outlined
                size="small"
                :disabled="!quickPickIsoId"
                @click="addFactoryFromIso"
              />
              <Button
                type="button"
                label="Thêm dòng trống"
                icon="pi pi-plus"
                severity="secondary"
                text
                size="small"
                @click="addEmptyFactory"
              />
            </div>
          </div>
          <div v-if="editForm.factories.length === 0" class="text-slate-400 text-center py-2">
            Chưa có dòng nhà máy / chứng chỉ ISO nào.
          </div>
          <div v-else class="space-y-2">
            <div
              v-for="(f, idx) in editForm.factories"
              :key="idx"
              class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center bg-slate-50 border border-slate-200 rounded p-2"
            >
              <div class="md:col-span-3">
                <InputText v-model="f.nha_may_san_xuat" placeholder="Tên nhà máy sản xuất" class="w-full" />
              </div>
              <div class="md:col-span-3">
                <InputText v-model="f.dia_chi_noi_san_xuat" placeholder="Địa chỉ nơi sản xuất" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="f.so_gcn_iso_pt1" placeholder="Số chứng chỉ ISO" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="f.ngay_het_han_iso_pt1" type="date" title="Ngày hết hạn ISO" class="w-full" />
              </div>
              <div class="md:col-span-1">
                <InputText v-model="f.to_chuc_cap_iso_pt1" placeholder="Tổ chức cấp" class="w-full" />
              </div>
              <div class="md:col-span-1 flex justify-end">
                <Button
                  type="button"
                  icon="pi pi-trash"
                  severity="danger"
                  text
                  rounded
                  size="small"
                  @click="editForm.factories.splice(idx, 1)"
                />
              </div>
            </div>
          </div>
        </div>

        <!-- 3. Kết quả đo kiểm (1-N) -->
        <div class="border border-slate-200 rounded-lg p-3 space-y-2.5">
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-1.5">
            <h4 class="text-slate-800">3. Kết quả đo kiểm / Thử nghiệm (1-N)</h4>
            <div class="flex flex-wrap items-center gap-1.5">
              <Select
                v-model="quickPickLabId"
                :options="catalogs.labs"
                option-label="ten_don_vi_do_kiem_vn"
                option-value="id"
                filter
                placeholder="Chọn nhanh Đơn vị đo kiểm..."
                class="w-72"
              />
              <Button
                type="button"
                label="Thêm từ ĐVĐK"
                icon="pi pi-plus"
                severity="secondary"
                outlined
                size="small"
                :disabled="!quickPickLabId"
                @click="addTestReportFromLab"
              />
              <Button
                type="button"
                label="Thêm dòng trống"
                icon="pi pi-plus"
                severity="secondary"
                text
                size="small"
                @click="addEmptyTestReport"
              />
            </div>
          </div>
          <div v-if="editForm.test_reports.length === 0" class="text-slate-400 text-center py-2">
            Chưa có kết quả đo kiểm nào.
          </div>
          <div v-else class="space-y-2">
            <div
              v-for="(t, idx) in editForm.test_reports"
              :key="idx"
              class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center bg-slate-50 border border-slate-200 rounded p-2"
            >
              <div class="md:col-span-3">
                <InputText v-model="t.ten_don_vi_do_kiem_vn" placeholder="Đơn vị đo kiểm (VN)" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="t.so_ket_qua_do_kiem" placeholder="Số KQĐK" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="t.ngay_cap_ket_qua_do" type="date" title="Ngày cấp KQĐK" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="t.serial_mau_san_pham_do_kiem" placeholder="Serial mẫu ĐK" class="w-full" />
              </div>
              <div class="md:col-span-2">
                <InputText v-model="t.nguon_goc_sp_mau" placeholder="Nguồn gốc mẫu" class="w-full" />
              </div>
              <div class="md:col-span-1 flex justify-end">
                <Button
                  type="button"
                  icon="pi pi-trash"
                  severity="danger"
                  text
                  rounded
                  size="small"
                  @click="editForm.test_reports.splice(idx, 1)"
                />
              </div>
            </div>
          </div>
        </div>

        <!-- 4. Lô hàng & Chứng từ PT7 (1-N) -->
        <div
          v-if="editForm.phuong_thuc_chung_nhan === '7'"
          class="border border-sky-200 bg-sky-50/40 rounded-lg p-3 space-y-3"
        >
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-sky-200 pb-1.5">
            <h4 class="text-sky-900">4. Lô hàng Phương thức 7 & Danh sách Tờ khai / Hóa đơn (1-N)</h4>
            <div class="flex gap-1.5">
              <Button type="button" label="+ Tờ khai HQ" severity="info" outlined size="small" @click="addPt7Doc('TKHQ')" />
              <Button type="button" label="+ Hóa đơn" severity="secondary" outlined size="small" @click="addPt7Doc('HOA_DON')" />
            </div>
          </div>
          <div class="grid grid-cols-1 md:grid-cols-4 gap-2.5">
            <div class="space-y-1">
              <label class="block text-slate-600">Số ĐK KTCL</label>
              <InputText v-model="editForm.pt7_lot.so_dang_ky_ktcl_pt7" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Ngày XN ĐK KTCL</label>
              <InputText v-model="editForm.pt7_lot.ngay_xac_nhan_dang_ky_ktcl_pt7" type="date" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Số lượng SP lô hàng</label>
              <InputText v-model="editForm.pt7_lot.so_luong_sp_cua_lo_hang_pt7" type="number" class="w-full" />
            </div>
            <div class="space-y-1">
              <label class="block text-slate-600">Ghi chú lô hàng</label>
              <InputText v-model="editForm.pt7_lot.ghi_chu_thong_tin_lo_hang_pt7" class="w-full" />
            </div>
          </div>
          <div v-if="editForm.pt7_lot.docs.length > 0" class="space-y-2">
            <div
              v-for="(doc, idx) in editForm.pt7_lot.docs"
              :key="idx"
              class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center bg-white border border-sky-200 rounded p-2"
            >
              <div class="md:col-span-4">
                <Select
                  v-model="doc.doc_type"
                  :options="docTypeOptions"
                  option-label="label"
                  option-value="value"
                  class="w-full"
                />
              </div>
              <div class="md:col-span-4">
                <InputText v-model="doc.so_chung_tu" placeholder="Số Tờ khai / Số Hóa đơn" class="w-full" />
              </div>
              <div class="md:col-span-3">
                <InputText v-model="doc.ngay_chung_tu" type="date" class="w-full" />
              </div>
              <div class="md:col-span-1 flex justify-end">
                <Button
                  type="button"
                  icon="pi pi-trash"
                  severity="danger"
                  text
                  rounded
                  size="small"
                  @click="editForm.pt7_lot.docs.splice(idx, 1)"
                />
              </div>
            </div>
          </div>
        </div>
      </div>

      <template #footer>
        <div class="w-full flex flex-wrap items-center justify-between gap-3">
          <div v-if="products.length > 1" class="flex flex-wrap items-center gap-4 text-left">
            <label class="inline-flex items-center gap-1.5 text-slate-700 cursor-pointer">
              <Checkbox v-model="editForm.apply_factories_all" :binary="true" />
              <span>Áp dụng Nhà máy &amp; ISO cho tất cả {{ products.length }} SP</span>
            </label>
            <label class="inline-flex items-center gap-1.5 text-slate-700 cursor-pointer">
              <Checkbox v-model="editForm.apply_hsx_all" :binary="true" />
              <span>Áp dụng Hãng SX &amp; Nguồn gốc cho tất cả SP</span>
            </label>
          </div>
          <div class="flex items-center gap-2 ml-auto">
            <Button label="Hủy" severity="secondary" text size="small" @click="editProdDialog = false" />
            <Button label="Lưu sản phẩm" icon="pi pi-save" size="small" :loading="editProdSaving" @click="saveEditProduct" />
          </div>
        </div>
      </template>
    </Dialog>

    <!-- DIALOG: THÊM SẢN PHẨM VÀO HỒ SƠ -->
    <Dialog v-model:visible="addProdDialog" header="Thêm sản phẩm vào hồ sơ" modal :style="{ width: '680px' }">
      <div class="space-y-3">
        <div class="space-y-1">
          <label class="block text-slate-600">Chọn từ Danh mục Tên sản phẩm</label>
          <Select
            v-model="addProdForm.tensp_id"
            :options="catalogs.products"
            option-label="ten_san_pham_vn"
            option-value="id"
            filter
            show-clear
            placeholder="Tìm tên sản phẩm..."
            class="w-full"
            @update:model-value="onSelectAddProdTemplate"
          />
        </div>
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="space-y-1">
            <label class="block text-slate-600">Tên sản phẩm (VN) *</label>
            <InputText v-model="addProdForm.ten_san_pham_vn" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Tên sản phẩm (EN)</label>
            <InputText v-model="addProdForm.ten_san_pham_en" class="w-full" />
          </div>
          <div class="space-y-1 md:col-span-2">
            <label class="block text-slate-600">Ký hiệu (nhiều ký hiệu cách nhau dấu ";") *</label>
            <InputText v-model="addProdForm.ds_ky_hieu" placeholder="VD: MODEL-1; MODEL-2" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Nhãn hiệu</label>
            <InputText v-model="addProdForm.nhanhieu" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Mã HS (XXXX.XX.XX)</label>
            <InputText v-model="addProdForm.ma_hs" placeholder="8517.62.59" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Phương thức</label>
            <Select v-model="addProdForm.phuong_thuc_chung_nhan" :options="ptOptions.slice(0, 2)" option-label="label" option-value="value" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Nguồn gốc</label>
            <Select v-model="addProdForm.nguon_goc_nhap_khau_sxtn" :options="nguonGocOptions" class="w-full" />
          </div>
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">QCVN áp dụng</label>
          <MultiSelect
            v-model="addProdForm.qcvn_list"
            :options="catalogs.qcvns"
            option-label="label"
            option-value="value"
            filter
            display="chip"
            class="w-full"
          />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="addProdDialog = false" />
        <Button label="Thêm sản phẩm" icon="pi pi-plus" size="small" :loading="addProdSaving" @click="submitAddProduct" />
      </template>
    </Dialog>

    <!-- DIALOG: NHÂN BẢN SẢN PHẨM -->
    <Dialog v-model:visible="copyDialog" header="Nhân bản sản phẩm sang ký hiệu mới" modal :style="{ width: '480px' }">
      <div v-if="copySource" class="space-y-3">
        <Message severity="info" :closable="false">
          Nhân bản sạch từ "{{ copySource.ten_san_pham_vn }} ({{ copySource.ky_hieu }})" (giữ thông số sản phẩm, QCVN, Nhà máy/ISO; không copy số GCN/đợt duyệt/KQĐK riêng).
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Danh sách ký hiệu mới (cách nhau bởi dấu ";") *</label>
          <Textarea v-model="copyKyHieu" rows="3" placeholder="MODEL-B1; MODEL-B2" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="copyDialog = false" />
        <Button label="Nhân bản" icon="pi pi-copy" size="small" :loading="copySaving" @click="submitCopyProduct" />
      </template>
    </Dialog>

    <!-- DIALOG: CHỌN LẠI DN TỪ DANH MỤC 3 CẤP -->
    <Dialog v-model:visible="dnDialog" header="Chọn lại Doanh nghiệp từ Danh mục 3 cấp" modal :style="{ width: '560px' }">
      <div class="space-y-3">
        <div class="space-y-1">
          <label class="block text-slate-600">1. Doanh nghiệp đề nghị CNHQ</label>
          <Select
            v-model="dnPick.dn1_id"
            :options="catalogs.enterprises"
            option-label="don_vi_de_nghi_cnhq_vn"
            option-value="id"
            filter
            class="w-full"
            @update:model-value="onPickDn1"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">2. Đơn vị báo phí</label>
          <Select
            v-model="dnPick.dn2_id"
            :options="dn2Options"
            option-label="ten_don_vi_bao_phi"
            option-value="id"
            filter
            show-clear
            :disabled="dn2Options.length === 0"
            class="w-full"
            @update:model-value="onPickDn2"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">3. Người liên hệ</label>
          <Select
            v-model="dnPick.dn3_id"
            :options="dn3Options"
            option-label="nguoi_lien_he"
            option-value="id"
            filter
            show-clear
            :disabled="dn3Options.length === 0"
            class="w-full"
          />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="dnDialog = false" />
        <Button label="Áp dụng vào hồ sơ" icon="pi pi-check" size="small" :disabled="!dnPick.dn1_id" @click="applyDnPick" />
      </template>
    </Dialog>

    <!-- DIALOG: COMBO -->
    <Dialog v-model:visible="comboDialog" header="Thiết lập hình thức & Thu tiền Combo" modal :style="{ width: '540px' }">
      <div class="space-y-3 text-[13px]">
        <div class="space-y-1">
          <label class="block text-slate-600">Hình thức Combo</label>
          <Select v-model="comboForm.hinhthuc_combo" :options="comboOptions" class="w-full" />
        </div>
        <div v-if="comboForm.hinhthuc_combo !== 'Không Combo'" class="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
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
        <Message severity="info" :closable="false">
          Chọn <strong>Combo toàn phần</strong> sẽ không phát hành Thông báo phí riêng; <strong>Combo 1 phần</strong> vẫn phát hành TBP và hiển thị số tiền đã thu trước cho Kế toán đối chiếu.
        </Message>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="comboDialog = false" />
        <Button label="Lưu Combo" icon="pi pi-check" size="small" :loading="comboSaving" @click="saveCombo" />
      </template>
    </Dialog>

    <!-- DIALOG: TIẾP NHẬN CHÍNH THỨC (+ NHẬP COMBO TÙY CHỌN) -->
    <Dialog v-model:visible="receiveDialog" header="Xác nhận Tiếp nhận chính thức hồ sơ" modal :style="{ width: '540px' }">
      <div class="space-y-3 text-[13px]">
        <Message severity="info" :closable="false">
          Tiếp nhận chính thức hồ sơ <strong>{{ dossier?.so_ho_so }}</strong> và chuyển sang trạng thái <strong>Chờ phân công</strong>.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Hình thức Combo</label>
          <Select v-model="receiveForm.hinhthuc_combo" :options="comboOptions" class="w-full" />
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

    <!-- DIALOG: SỬA Ý KIẾN -->
    <Dialog v-model:visible="editCommentDialog" header="Chỉnh sửa ý kiến" modal :style="{ width: '480px' }">
      <div class="space-y-3">
        <div class="space-y-1">
          <label class="block text-slate-600">Nội dung ý kiến *</label>
          <Textarea v-model="editCommentForm.y_kien" rows="3" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ghi chú</label>
          <InputText v-model="editCommentForm.ghi_chu" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="editCommentDialog = false" />
        <Button label="Cập nhật" icon="pi pi-check" size="small" :loading="savingComment" @click="saveEditComment" />
      </template>
    </Dialog>

    <!-- Dialog Trả lại hồ sơ Online cho KH bổ sung -->
    <Dialog v-model:visible="returnOnlineDialog" header="Trả lại hồ sơ Online cho khách hàng bổ sung" modal :style="{ width: '520px' }">
      <div class="space-y-3 text-[13px]">
        <Message severity="warn" :closable="false">
          Trạng thái hồ sơ sẽ chuyển thành <strong>Chờ bổ sung hồ sơ</strong> và hệ thống sẽ gửi email thông báo kèm nội dung bên dưới cho khách hàng.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700 font-medium">Nội dung yêu cầu khách hàng bổ sung *</label>
          <Textarea
            v-model="returnOnlineReason"
            rows="4"
            placeholder="Ghi rõ giấy tờ còn thiếu, sai lệch hoặc nội dung cần sửa..."
            class="w-full"
          />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="returnOnlineDialog = false" />
        <Button
          label="Xác nhận trả lại &amp; Gửi Email"
          icon="pi pi-send"
          severity="warn"
          size="small"
          :loading="returningOnline"
          @click="submitReturnOnline"
        />
      </template>
    </Dialog>
  </div>
</template>
