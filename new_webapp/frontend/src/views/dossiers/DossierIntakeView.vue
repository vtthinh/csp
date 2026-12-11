<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Message from 'primevue/message'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const router = useRouter()
const toast = useToast()
const auth = useAuthStore()

const activeTab = ref('0')
const loadingOptions = ref(false)
const submitting = ref(false)

// Options loaded from backend
const options = reactive({
  enterprises: [],
  products: [],
  qcvns: [],
  ttbs_templates: [],
})

const billingUnits = ref([])
const contacts = ref([])
const loadingDn2 = ref(false)
const loadingDn3 = ref(false)

const todayStr = new Date().toISOString().slice(0, 10)
const defaultMaI = ['A', 'B', 'C'].includes(String(auth.user?.ma_i || '').toUpperCase())
  ? String(auth.user.ma_i).toUpperCase()
  : 'A'
const defaultMien = defaultMaI === 'B' ? 'MN' : defaultMaI === 'C' ? 'MT' : 'MB'

const form = reactive({
  ma_i: defaultMaI,
  ngay_dang_ky: todayStr,
  hinh_thuc_nop_hs: 'Nộp HS trực tiếp',
  loaihinh_dn_cnhq: 'Chứng nhận mới',
  tra_kq_tai: `Trả KQ tại ${defaultMien}`,
  hinh_thuc_tra: 'Trả trực tiếp',
  hinhthuc_combo: 'Không Combo',
  combo_hd: '',
  combo_dg: null,
  combo_so_hoa_don: '',
  combo_ngay_thu: '',
  dia_chi_danh_gia: '',
  ghichu: '',

  // DN1
  dn1_id: null,
  don_vi_de_nghi_cnhq_vn: '',
  don_vi_de_nghi_cnhq_en: '',
  ma_so_dn: '',
  dia_chi_dang_ky_kinh_doanh: '',
  dia_chi_en: '',
  email_nhan_hoa_don: '',

  // DN2
  dn2_id: null,
  ten_don_vi_bao_phi: '',
  ma_so_dn_bao_phi: '',
  dia_chi_dkkd_don_vi_bao_phi: '',
  email_dvbp: '',

  // DN3
  dn3_id: null,
  nguoi_lien_he: '',
  so_dien_thoai: '',
  email_nlh: '',
  cccd: '',

  // Product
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

  // PT7 fields
  so_dang_ky_ktcl_pt7: '',
  ngay_xac_nhan_dang_ky_ktcl_pt7: '',
  so_luong_sp_cua_lo_hang_pt7: '',
  so_to_khai_hai_quan_pt7: '',
  ngay_to_khai_hai_quan_pt7: '',
  so_hoa_don_pt7: '',
  ngay_hoa_don_pt7: '',
  ghi_chu_thong_tin_lo_hang_pt7: '',
})

const selectedTtbs = ref('')

const regionOptions = [
  { label: 'Miền Bắc (A - MB)', value: 'A' },
  { label: 'Miền Nam (B - MN)', value: 'B' },
  { label: 'Miền Trung (C - MT)', value: 'C' },
]

const nopOptions = ['Nộp HS trực tiếp', 'Nộp qua bưu điện', 'Nộp trực tuyến / Email']
const loaiHinhOptions = ['Chứng nhận mới', 'Chứng nhận mở rộng', 'Chứng nhận lại', 'Đánh giá giám sát']
const traTaiOptions = ['Trả KQ tại MB', 'Trả KQ tại MN', 'Trả KQ tại MT']
const htTraOptions = ['Trả trực tiếp', 'Gửi chuyển phát nhanh', 'Trả bản điện tử']
const comboOptions = ['Không Combo', 'Combo 1 phần', 'Combo toàn phần']
const ptOptions = [
  { label: 'Phương thức 3 (thời hạn 5 năm - 1 ngày)', value: '3' },
  { label: 'Phương thức 7 (theo lô hàng)', value: '7' },
]
const nguonGocOptions = ['Nhập khẩu', 'Sản xuất trong nước']

const parsedKyHieus = computed(() =>
  String(form.ds_ky_hieu || '')
    .split(';')
    .map((s) => s.trim())
    .filter(Boolean),
)

const hsCodeInvalid = computed(() => {
  const v = String(form.ma_hs || '').trim()
  return v !== '' && !/^\d{4}\.\d{2}\.\d{2}$/.test(v)
})

function splitQcvnSafe(raw) {
  if (!raw) return []
  const placeholder = '2G__COMMA__3G'
  const protectedStr = String(raw).replace(/2G\s*,\s*3G/gi, placeholder)
  return protectedStr
    .split(/[,;]+/)
    .map((s) => s.trim().replace(new RegExp(placeholder, 'g'), '2G, 3G'))
    .filter(Boolean)
}

async function loadOptions() {
  loadingOptions.value = true
  try {
    const data = await http.get('/dossiers/intake-options')
    options.enterprises = data.enterprises || []
    options.products = data.products || []
    options.qcvns = (data.qcvns || []).map((q) => ({ label: q.qcvn, value: q.qcvn }))
    options.ttbs_templates = (data.ttbs_templates || []).map((t) => ({ label: t.ttbs, value: t.ttbs }))
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được danh mục tiếp nhận', detail: err.message, life: 4000 })
  } finally {
    loadingOptions.value = false
  }
}

async function onSelectDn1(dn1Id) {
  billingUnits.value = []
  contacts.value = []
  form.dn2_id = null
  form.dn3_id = null

  const found = options.enterprises.find((e) => Number(e.id) === Number(dn1Id))
  if (!found) return

  form.don_vi_de_nghi_cnhq_vn = found.don_vi_de_nghi_cnhq_vn || ''
  form.don_vi_de_nghi_cnhq_en = found.don_vi_de_nghi_cnhq_en || ''
  form.ma_so_dn = found.ma_so_dn || ''
  form.dia_chi_dang_ky_kinh_doanh = found.dia_chi_dang_ky_kinh_doanh || ''
  form.dia_chi_en = found.dia_chi_en || ''
  form.email_nhan_hoa_don = found.email_nhan_hoa_don || ''

  // Mặc định ĐVBP bằng DN đề nghị
  form.ten_don_vi_bao_phi = found.don_vi_de_nghi_cnhq_vn || ''
  form.ma_so_dn_bao_phi = found.ma_so_dn || ''
  form.dia_chi_dkkd_don_vi_bao_phi = found.dia_chi_dang_ky_kinh_doanh || ''
  form.email_dvbp = found.email_nhan_hoa_don || ''

  loadingDn2.value = true
  try {
    const res = await http.get(`/catalogs/enterprises/${dn1Id}/billing-units`)
    billingUnits.value = res.items || []
    if (billingUnits.value.length === 1) {
      form.dn2_id = billingUnits.value[0].id
      await onSelectDn2(billingUnits.value[0].id)
    }
  } catch {
    billingUnits.value = []
  } finally {
    loadingDn2.value = false
  }
}

async function onSelectDn2(dn2Id) {
  contacts.value = []
  form.dn3_id = null

  const found = billingUnits.value.find((b) => Number(b.id) === Number(dn2Id))
  if (!found) return

  form.ten_don_vi_bao_phi = found.ten_don_vi_bao_phi || ''
  form.ma_so_dn_bao_phi = found.ma_so_dn_bao_phi || ''
  form.dia_chi_dkkd_don_vi_bao_phi = found.dia_chi_dkkd_don_vi_bao_phi || ''
  form.email_dvbp = found.email_dvbp || ''

  loadingDn3.value = true
  try {
    const res = await http.get(`/catalogs/billing-units/${dn2Id}/contacts`)
    contacts.value = res.items || []
    if (contacts.value.length === 1) {
      form.dn3_id = contacts.value[0].id
      onSelectDn3(contacts.value[0].id)
    }
  } catch {
    contacts.value = []
  } finally {
    loadingDn3.value = false
  }
}

function onSelectDn3(dn3Id) {
  const found = contacts.value.find((c) => Number(c.id) === Number(dn3Id))
  if (!found) return
  form.nguoi_lien_he = found.nguoi_lien_he || ''
  form.so_dien_thoai = found.so_dien_thoai || ''
  form.email_nlh = found.email_nlh || ''
  form.cccd = found.cccd || ''
}

function onSelectProductTemplate(tenspId) {
  const found = options.products.find((p) => Number(p.id) === Number(tenspId))
  if (!found) return
  form.ten_san_pham_vn = found.ten_san_pham_vn || ''
  form.ten_san_pham_en = found.ten_san_pham_en || ''
  form.ma_loai_hinh_s = found.ma_s || 'A'
  if (found.qcvn) {
    form.qcvn_list = splitQcvnSafe(found.qcvn)
  }
}

function appendTtbs() {
  if (!selectedTtbs.value) return
  form.thong_tin_bo_sung = form.thong_tin_bo_sung
    ? `${form.thong_tin_bo_sung}; ${selectedTtbs.value}`
    : selectedTtbs.value
  selectedTtbs.value = ''
}

async function submitSingle() {
  if (!form.don_vi_de_nghi_cnhq_vn.trim() || !form.ten_san_pham_vn.trim() || parsedKyHieus.value.length === 0) {
    toast.add({
      severity: 'warn',
      summary: 'Thiếu thông tin bắt buộc',
      detail: 'Vui lòng nhập Doanh nghiệp, Tên sản phẩm và ít nhất 1 Ký hiệu.',
      life: 4000,
    })
    return
  }
  if (hsCodeInvalid.value) {
    toast.add({
      severity: 'warn',
      summary: 'Mã HS chưa đúng định dạng',
      detail: 'Mã HS phải có dạng XXXX.XX.XX (VD: 8517.62.59) hoặc để trống.',
      life: 4000,
    })
    return
  }

  submitting.value = true
  try {
    const res = await http.post('/dossiers', { ...form })
    toast.add({
      severity: 'success',
      summary: 'Đã tiếp nhận hồ sơ mới',
      detail: `Số hồ sơ ${res.so_ho_so} (${res.product_count} sản phẩm)`,
      life: 4500,
    })
    router.push({ name: 'dossier-detail', params: { id: res.id } })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể lưu hồ sơ', detail: err.message, life: 5000 })
  } finally {
    submitting.value = false
  }
}

// =========================================================================
// TAB 2: IMPORT HÀNG LOẠT (CSV / EXCEL COPY-PASTE)
// =========================================================================
const IMPORT_COLUMNS = [
  'nhom_ho_so',
  'don_vi_de_nghi_cnhq_vn',
  'ma_so_dn',
  'ten_san_pham_vn',
  'ky_hieu',
  'nhanhieu',
  'ma_hs',
  'phuong_thuc_chung_nhan',
  'nguon_goc_nhap_khau_sxtn',
  'quy_chuan_ky_thuat',
  'ngay_dang_ky',
  'hinh_thuc_nop_hs',
  'loaihinh_dn_cnhq',
  'hinhthuc_combo',
  'nguoi_lien_he',
  'so_dien_thoai',
  'thong_tin_bo_sung',
  'so_dang_ky_ktcl_pt7',
  'ngay_xac_nhan_dang_ky_ktcl_pt7',
  'so_luong_sp_cua_lo_hang_pt7',
]

const rawImportText = ref('')
const parsedRows = ref([])
const dryRunResult = ref(null)
const dryRunning = ref(false)
const committing = ref(false)
const uploadingFile = ref(false)
const uploadedFileName = ref('')
const importCreated = ref([])
const groupMode = ref('by_enterprise')
const groupModeOptions = [
  { label: 'Mặc định -> Gộp các dòng cùng Doanh nghiệp thành 1 hồ sơ', value: 'by_enterprise' },
  { label: 'Gộp tất cả dòng trong file vào chung 1 hồ sơ', value: 'single_dossier' },
  { label: 'Mỗi dòng trong file tạo thành 1 hồ sơ riêng', value: 'per_row' },
]

async function downloadExcelTemplate() {
  try {
    await http.download('/dossiers/import-excel/template', {}, 'Mau_Import_Ho_So_CNHQ.xlsx')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được file mẫu', detail: err.message, life: 4000 })
  }
}

function parseDelimitedText(text) {
  const clean = text.replace(/^\uFEFF/, '').trim()
  if (!clean) return []
  const firstLine = clean.split(/\r?\n/)[0] || ''
  const delimiter = firstLine.includes('\t') ? '\t' : ','

  const matrix = []
  let row = []
  let field = ''
  let inQuotes = false
  for (let i = 0; i < clean.length; i++) {
    const ch = clean[i]
    const next = clean[i + 1]
    if (inQuotes) {
      if (ch === '"' && next === '"') {
        field += '"'
        i++
      } else if (ch === '"') {
        inQuotes = false
      } else {
        field += ch
      }
    } else if (ch === '"') {
      inQuotes = true
    } else if (ch === delimiter) {
      row.push(field.trim())
      field = ''
    } else if (ch === '\r' && next === '\n') {
      row.push(field.trim())
      matrix.push(row)
      row = []
      field = ''
      i++
    } else if (ch === '\n' || ch === '\r') {
      row.push(field.trim())
      matrix.push(row)
      row = []
      field = ''
    } else {
      field += ch
    }
  }
  if (field !== '' || row.length > 0) {
    row.push(field.trim())
    matrix.push(row)
  }

  if (matrix.length < 2) return []
  const headers = matrix[0].map((h) => h.trim().toLowerCase())
  const objects = []
  for (let r = 1; r < matrix.length; r++) {
    const cols = matrix[r]
    if (cols.every((c) => !c)) continue
    const obj = {}
    headers.forEach((h, idx) => {
      if (h) obj[h] = cols[idx] ?? ''
    })
    objects.push(obj)
  }
  return objects
}

async function handleFileUpload(event) {
  const inputEl = event.target
  const file = inputEl?.files?.[0]
  if (!file) return

  dryRunResult.value = null
  importCreated.value = []
  uploadedFileName.value = ''

  const formData = new FormData()
  formData.append('file', file)

  uploadingFile.value = true
  try {
    const res = await http.post('/dossiers/import-excel/parse-file', formData)
    parsedRows.value = Array.isArray(res?.rows) ? res.rows : []
    uploadedFileName.value = res?.filename || file.name
    rawImportText.value = ''
    toast.add({
      severity: 'success',
      summary: 'Đã đọc file Excel/CSV',
      detail: `Đọc thành công ${parsedRows.value.length} dòng từ "${uploadedFileName.value}". Nhấn "1. Kiểm tra hợp lệ (Dry Run)" để kiểm tra.`,
      life: 4000,
    })
  } catch (err) {
    parsedRows.value = []
    toast.add({ severity: 'error', summary: 'Không đọc được file Excel', detail: err.message, life: 5000 })
  } finally {
    uploadingFile.value = false
    if (inputEl) inputEl.value = ''
  }
}

function parseImportNow() {
  dryRunResult.value = null
  importCreated.value = []
  uploadedFileName.value = ''
  parsedRows.value = parseDelimitedText(rawImportText.value)
  if (parsedRows.value.length === 0) {
    toast.add({
      severity: 'warn',
      summary: 'Chưa đọc được dòng dữ liệu',
      detail: 'Đảm bảo dòng đầu tiên là tên cột chuẩn và có ít nhất 1 dòng dữ liệu bên dưới.',
      life: 4000,
    })
  }
}

function clearImportData() {
  rawImportText.value = ''
  parsedRows.value = []
  dryRunResult.value = null
  uploadedFileName.value = ''
  importCreated.value = []
}

async function runDryRun() {
  if (parsedRows.value.length === 0) {
    parseImportNow()
    if (parsedRows.value.length === 0) return
  }
  dryRunning.value = true
  try {
    dryRunResult.value = await http.post('/dossiers/import-excel', {
      dry_run: true,
      group_mode: groupMode.value,
      rows: parsedRows.value,
    })
    if (dryRunResult.value.can_import) {
      toast.add({
        severity: 'success',
        summary: 'Kiểm tra hợp lệ',
        detail: `Sẵn sàng tạo ${dryRunResult.value.dossiers_to_create} hồ sơ mới (0 lỗi).`,
        life: 3500,
      })
    } else {
      toast.add({
        severity: 'error',
        summary: 'Phát hiện lỗi dữ liệu',
        detail: `Có ${dryRunResult.value.errors.length} dòng bị lỗi cần chỉnh sửa trước khi ghi DB.`,
        life: 4500,
      })
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi kiểm tra import', detail: err.message, life: 4500 })
  } finally {
    dryRunning.value = false
  }
}

async function commitImport() {
  if (!dryRunResult.value?.can_import) return
  committing.value = true
  try {
    const res = await http.post('/dossiers/import-excel', {
      dry_run: false,
      group_mode: groupMode.value,
      rows: parsedRows.value,
    })
    importCreated.value = res.created_dossiers || []
    dryRunResult.value = null
    parsedRows.value = []
    rawImportText.value = ''
    uploadedFileName.value = ''
    toast.add({ severity: 'success', summary: 'Import thành công', detail: res.message, life: 5000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Import thất bại', detail: err.message, life: 5000 })
  } finally {
    committing.value = false
  }
}

onMounted(() => {
  loadOptions()
})
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Đăng ký & Tiếp nhận Hồ sơ CNHQ</h1>
        <p class="text-slate-500 mt-0.5">
          Cấp số hồ sơ tự động nguyên tử (không trùng số khi nhiều cán bộ nhập cùng lúc) và hỗ trợ import hàng loạt từ Excel/CSV.
        </p>
      </div>
      <Button
        label="Quay lại Danh sách hồ sơ"
        icon="pi pi-arrow-left"
        severity="secondary"
        outlined
        size="small"
        @click="router.push({ name: 'dossiers' })"
      />
    </div>

    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <Tabs v-model:value="activeTab">
        <TabList>
          <Tab value="0">Tiếp nhận hồ sơ đơn</Tab>
          <Tab value="1">Import hàng loạt (Excel / CSV)</Tab>
        </TabList>
        <TabPanels>
          <!-- TAB 1: SINGLE INTAKE -->
          <TabPanel value="0">
            <form class="space-y-4 pt-2" @submit.prevent="submitSingle">
              <!-- Section 1: Thông tin tiếp nhận -->
              <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
                <h3 class="text-slate-800 border-b border-slate-100 pb-2">1. Thông tin chung tiếp nhận</h3>
                <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                  <div class="space-y-1">
                    <label class="block text-slate-600">Khu vực / Miền *</label>
                    <Select v-model="form.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Ngày đăng ký *</label>
                    <InputText v-model="form.ngay_dang_ky" type="date" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Hình thức nộp HS</label>
                    <Select v-model="form.hinh_thuc_nop_hs" :options="nopOptions" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Loại hình ĐN CNHQ</label>
                    <Select v-model="form.loaihinh_dn_cnhq" :options="loaiHinhOptions" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Trả kết quả tại</label>
                    <Select v-model="form.tra_kq_tai" :options="traTaiOptions" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Hình thức trả KQ</label>
                    <Select v-model="form.hinh_thuc_tra" :options="htTraOptions" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Hình thức Combo</label>
                    <Select v-model="form.hinhthuc_combo" :options="comboOptions" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Địa chỉ đánh giá (nếu có)</label>
                    <InputText v-model="form.dia_chi_danh_gia" placeholder="Địa chỉ đánh giá tại cơ sở..." class="w-full" />
                  </div>
                </div>

                <!-- Thông tin Hợp đồng & Tiền thu trước Combo (tùy chọn cho Combo 1 phần / Combo toàn phần) -->
                <div
                  v-if="form.hinhthuc_combo !== 'Không Combo'"
                  class="rounded-lg border border-amber-200 bg-amber-50/60 p-3 space-y-2.5"
                >
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <span class="font-medium text-amber-900">
                      Thông tin Hợp đồng &amp; Thu tiền trước ({{ form.hinhthuc_combo }} — tùy chọn)
                    </span>
                    <span class="text-xs text-amber-700">
                      {{ form.hinhthuc_combo === 'Combo toàn phần' ? 'Không phát hành TBP riêng cho hồ sơ này' : 'Kế toán sẽ nhìn thấy số tiền đã thu trước khi đối chiếu TBP' }}
                    </span>
                  </div>
                  <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số hợp đồng Combo</label>
                      <InputText v-model="form.combo_hd" placeholder="VD: 12/HĐ-COMBO..." class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số tiền đã thu (VNĐ)</label>
                      <InputNumber v-model="form.combo_dg" :min="0" fluid placeholder="0" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số hóa đơn / Chứng từ thu</label>
                      <InputText v-model="form.combo_so_hoa_don" placeholder="Số HĐ (nếu đã xuất)..." class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Ngày thu tiền</label>
                      <InputText v-model="form.combo_ngay_thu" type="date" class="w-full" />
                    </div>
                  </div>
                </div>
              </div>

              <!-- Section 2: Doanh nghiệp 3 cấp -->
              <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
                <h3 class="text-slate-800 border-b border-slate-100 pb-2">
                  2. Thông tin Doanh nghiệp (Chọn liên kết 3 cấp: DN đề nghị → Đơn vị báo phí → Người liên hệ)
                </h3>
                <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
                  <div class="space-y-1">
                    <label class="block text-slate-600">Chọn DN đề nghị CNHQ</label>
                    <Select
                      v-model="form.dn1_id"
                      :options="options.enterprises"
                      option-label="don_vi_de_nghi_cnhq_vn"
                      option-value="id"
                      filter
                      show-clear
                      :loading="loadingOptions"
                      placeholder="Tìm theo tên DN..."
                      class="w-full"
                      @update:model-value="onSelectDn1"
                    />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Chọn Đơn vị báo phí</label>
                    <Select
                      v-model="form.dn2_id"
                      :options="billingUnits"
                      option-label="ten_don_vi_bao_phi"
                      option-value="id"
                      filter
                      show-clear
                      :loading="loadingDn2"
                      :disabled="!form.dn1_id || billingUnits.length === 0"
                      placeholder="Chọn ĐVBP (nếu khác DN1)..."
                      class="w-full"
                      @update:model-value="onSelectDn2"
                    />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Chọn Người liên hệ</label>
                    <Select
                      v-model="form.dn3_id"
                      :options="contacts"
                      option-label="nguoi_lien_he"
                      option-value="id"
                      filter
                      show-clear
                      :loading="loadingDn3"
                      :disabled="!form.dn2_id || contacts.length === 0"
                      placeholder="Chọn người liên hệ..."
                      class="w-full"
                      @update:model-value="onSelectDn3"
                    />
                  </div>
                </div>

                <div class="grid grid-cols-1 md:grid-cols-3 gap-3 pt-1">
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Tên DN đề nghị CNHQ (VN) *</label>
                    <InputText v-model="form.don_vi_de_nghi_cnhq_vn" class="w-full" required />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Mã số doanh nghiệp / MST</label>
                    <InputText v-model="form.ma_so_dn" class="w-full" />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Tên DN đề nghị (EN)</label>
                    <InputText v-model="form.don_vi_de_nghi_cnhq_en" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Email nhận hóa đơn</label>
                    <InputText v-model="form.email_nhan_hoa_don" class="w-full" />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Địa chỉ ĐKKD (VN)</label>
                    <InputText v-model="form.dia_chi_dang_ky_kinh_doanh" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Địa chỉ ĐKKD (EN)</label>
                    <InputText v-model="form.dia_chi_en" class="w-full" />
                  </div>
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Đơn vị báo phí</label>
                    <InputText v-model="form.ten_don_vi_bao_phi" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">MST Đơn vị báo phí</label>
                    <InputText v-model="form.ma_so_dn_bao_phi" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Người liên hệ</label>
                    <InputText v-model="form.nguoi_lien_he" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Số điện thoại</label>
                    <InputText v-model="form.so_dien_thoai" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Email người liên hệ</label>
                    <InputText v-model="form.email_nlh" class="w-full" />
                  </div>
                </div>
              </div>

              <!-- Section 3: Sản phẩm & Ký hiệu -->
              <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
                <h3 class="text-slate-800 border-b border-slate-100 pb-2">3. Thông tin Sản phẩm & Quy chuẩn kỹ thuật</h3>
                <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Chọn từ Danh mục Tên sản phẩm</label>
                    <Select
                      v-model="form.tensp_id"
                      :options="options.products"
                      option-label="ten_san_pham_vn"
                      option-value="id"
                      filter
                      show-clear
                      placeholder="Chọn từ danh mục sản phẩm..."
                      class="w-full"
                      @update:model-value="onSelectProductTemplate"
                    />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Phương thức chứng nhận *</label>
                    <Select
                      v-model="form.phuong_thuc_chung_nhan"
                      :options="ptOptions"
                      option-label="label"
                      option-value="value"
                      class="w-full"
                    />
                  </div>

                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Tên sản phẩm (VN) *</label>
                    <InputText v-model="form.ten_san_pham_vn" class="w-full" required />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Nguồn gốc *</label>
                    <Select v-model="form.nguon_goc_nhap_khau_sxtn" :options="nguonGocOptions" class="w-full" />
                  </div>

                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Tên sản phẩm (EN)</label>
                    <InputText v-model="form.ten_san_pham_en" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Nhãn hiệu</label>
                    <InputText v-model="form.nhanhieu" class="w-full" />
                  </div>

                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">
                      Danh sách Ký hiệu sản phẩm (phân cách nhiều ký hiệu bằng dấu ";") *
                    </label>
                    <InputText
                      v-model="form.ds_ky_hieu"
                      placeholder="VD: MODEL-A1; MODEL-A2; MODEL-A3"
                      class="w-full"
                      required
                    />
                    <div v-if="parsedKyHieus.length > 0" class="flex flex-wrap items-center gap-1 pt-1">
                      <span class="text-slate-500">Sẽ tạo {{ parsedKyHieus.length }} dòng SP:</span>
                      <Tag v-for="(kh, i) in parsedKyHieus.slice(0, 12)" :key="i" :value="kh" severity="info" />
                      <span v-if="parsedKyHieus.length > 12" class="text-slate-500">
                        +{{ parsedKyHieus.length - 12 }} ký hiệu nữa
                      </span>
                    </div>
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Mã HS (XXXX.XX.XX)</label>
                    <InputText
                      v-model="form.ma_hs"
                      placeholder="VD: 8517.62.59"
                      class="w-full"
                      :invalid="hsCodeInvalid"
                    />
                    <small v-if="hsCodeInvalid" class="text-rose-600">Phải đúng dạng XXXX.XX.XX</small>
                  </div>

                  <div class="space-y-1 md:col-span-3">
                    <label class="block text-slate-600">Quy chuẩn kỹ thuật áp dụng (QCVN)</label>
                    <MultiSelect
                      v-model="form.qcvn_list"
                      :options="options.qcvns"
                      option-label="label"
                      option-value="value"
                      filter
                      display="chip"
                      placeholder="Chọn một hoặc nhiều QCVN..."
                      class="w-full"
                    />
                  </div>

                  <div class="space-y-1 md:col-span-2">
                    <label class="block text-slate-600">Thông tin bổ sung (TTBS)</label>
                    <Textarea v-model="form.thong_tin_bo_sung" rows="2" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Chèn nhanh mẫu TTBS</label>
                    <div class="flex gap-1.5">
                      <Select
                        v-model="selectedTtbs"
                        :options="options.ttbs_templates"
                        option-label="label"
                        option-value="value"
                        filter
                        placeholder="Chọn mẫu TTBS..."
                        class="w-full"
                      />
                      <Button type="button" icon="pi pi-plus" severity="secondary" outlined size="small" @click="appendTtbs" />
                    </div>
                  </div>
                </div>

                <!-- PT7 block -->
                <div
                  v-if="form.phuong_thuc_chung_nhan === '7'"
                  class="mt-2 p-3 bg-sky-50/70 border border-sky-200 rounded-lg space-y-2.5"
                >
                  <h4 class="text-sky-900">Thông tin Lô hàng (Phương thức 7)</h4>
                  <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số ĐK KTCL</label>
                      <InputText v-model="form.so_dang_ky_ktcl_pt7" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Ngày XN ĐK KTCL</label>
                      <InputText v-model="form.ngay_xac_nhan_dang_ky_ktcl_pt7" type="date" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số lượng SP lô hàng</label>
                      <InputText v-model="form.so_luong_sp_cua_lo_hang_pt7" type="number" min="1" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Ghi chú lô hàng</label>
                      <InputText v-model="form.ghi_chu_thong_tin_lo_hang_pt7" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số Tờ khai Hải quan</label>
                      <InputText v-model="form.so_to_khai_hai_quan_pt7" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Ngày TKHQ</label>
                      <InputText v-model="form.ngay_to_khai_hai_quan_pt7" type="date" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Số Hóa đơn thương mại</label>
                      <InputText v-model="form.so_hoa_don_pt7" class="w-full" />
                    </div>
                    <div class="space-y-1">
                      <label class="block text-slate-600">Ngày Hóa đơn</label>
                      <InputText v-model="form.ngay_hoa_don_pt7" type="date" class="w-full" />
                    </div>
                  </div>
                </div>

                <div class="space-y-1">
                  <label class="block text-slate-600">Ghi chú hồ sơ</label>
                  <InputText v-model="form.ghichu" placeholder="Ghi chú nội bộ khi tiếp nhận..." class="w-full" />
                </div>
              </div>

              <div class="flex items-center justify-end gap-2">
                <Button
                  type="button"
                  label="Hủy"
                  severity="secondary"
                  outlined
                  size="small"
                  @click="router.push({ name: 'dossiers' })"
                />
                <Button
                  type="submit"
                  label="Lưu & Cấp số hồ sơ mới"
                  icon="pi pi-check"
                  size="small"
                  :loading="submitting"
                />
              </div>
            </form>
          </TabPanel>

          <!-- TAB 2: BULK EXCEL/CSV IMPORT -->
          <TabPanel value="1">
            <div class="space-y-4 pt-2">
              <div class="flex flex-wrap items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded-lg p-3">
                <div class="text-slate-700">
                  Bước 1: Tải file mẫu Excel (<code>.xlsx</code>), điền dữ liệu theo các cột trong file mẫu (hoặc dùng file Excel theo mẫu VB.NET cũ), sau đó chọn file tải lên hoặc Copy-Paste trực tiếp bảng từ Excel vào khung bên dưới.
                </div>
                <Button
                  label="Tải file mẫu Excel (.xlsx)"
                  icon="pi pi-file-excel"
                  severity="success"
                  outlined
                  size="small"
                  @click="downloadExcelTemplate"
                />
              </div>

              <div class="grid grid-cols-1 lg:grid-cols-12 gap-3 items-end">
                <div class="lg:col-span-4 space-y-1">
                  <label class="block text-slate-600">Tải lên file Excel (.xlsx) hoặc .CSV / .TSV</label>
                  <input
                    type="file"
                    accept=".xlsx,.csv,.tsv,.txt"
                    :disabled="uploadingFile"
                    class="block w-full border border-slate-300 rounded px-2.5 py-1.5 bg-white"
                    @change="handleFileUpload"
                  />
                </div>
                <div class="lg:col-span-4 space-y-1">
                  <label class="block text-slate-600">Quy tắc gộp hồ sơ</label>
                  <Select
                    v-model="groupMode"
                    :options="groupModeOptions"
                    option-label="label"
                    option-value="value"
                    fluid
                  />
                </div>
                <div class="lg:col-span-4 flex flex-wrap items-center justify-end gap-2">
                  <Button
                    label="Đọc bảng dán"
                    icon="pi pi-table"
                    severity="secondary"
                    outlined
                    size="small"
                    :disabled="!rawImportText.trim()"
                    @click="parseImportNow"
                  />
                  <Button
                    label="1. Kiểm tra hợp lệ (Dry Run)"
                    icon="pi pi-verified"
                    severity="info"
                    size="small"
                    :loading="dryRunning || uploadingFile"
                    :disabled="parsedRows.length === 0"
                    @click="runDryRun"
                  />
                  <Button
                    label="2. Ghi vào CSDL"
                    icon="pi pi-database"
                    severity="success"
                    size="small"
                    :loading="committing"
                    :disabled="!dryRunResult?.can_import"
                    @click="commitImport"
                  />
                </div>
              </div>

              <div
                v-if="uploadedFileName"
                class="flex flex-wrap items-center justify-between gap-2 bg-emerald-50 border border-emerald-200 rounded-lg px-3 py-2 text-emerald-900"
              >
                <div class="flex items-center gap-2">
                  <i class="pi pi-file-excel text-emerald-600" />
                  <span>Đã nạp file <strong>{{ uploadedFileName }}</strong> ({{ parsedRows.length }} dòng dữ liệu).</span>
                </div>
                <Button label="Xóa file" icon="pi pi-times" text severity="danger" size="small" @click="clearImportData" />
              </div>

              <div class="space-y-1">
                <label class="block text-slate-600">
                  Hoặc dán trực tiếp bảng từ Excel (bao gồm dòng tiêu đề đầu tiên)
                </label>
                <Textarea
                  v-model="rawImportText"
                  rows="5"
                  class="w-full font-mono"
                  placeholder="Dán dữ liệu bảng từ Excel (bao gồm dòng tiêu đề đầu tiên)..."
                />
              </div>

              <!-- Kết quả Import đã thành công -->
              <Message v-if="importCreated.length > 0" severity="success" :closable="false">
                <div>
                  Đã tạo thành công {{ importCreated.length }} hồ sơ: {{ importCreated.join(', ') }}
                </div>
              </Message>

              <!-- Kết quả Dry-Run -->
              <div v-if="dryRunResult" class="space-y-2">
                <Message :severity="dryRunResult.can_import ? 'success' : 'error'" :closable="false">
                  <div v-if="dryRunResult.can_import">
                    Hợp lệ 100%! Tổng {{ dryRunResult.total_rows }} dòng sẽ tạo {{ dryRunResult.dossiers_to_create }} hồ sơ mới. Nhấn "2. Ghi vào CSDL" để hoàn tất.
                  </div>
                  <div v-else>
                    Phát hiện {{ dryRunResult.errors.length }} dòng bị lỗi (chưa ghi dữ liệu). Vui lòng sửa lại rồi kiểm tra lại.
                  </div>
                </Message>

                <div
                  v-if="dryRunResult.errors?.length"
                  class="bg-rose-50 border border-rose-200 rounded p-3 space-y-1 text-rose-800"
                >
                  <h4>Danh sách lỗi bắt buộc sửa:</h4>
                  <div v-for="(err, idx) in dryRunResult.errors" :key="idx">
                    - Dòng {{ err.row }}: {{ err.messages.join('; ') }}
                  </div>
                </div>

                <div
                  v-if="dryRunResult.warnings?.length"
                  class="bg-amber-50 border border-amber-200 rounded p-3 space-y-1 text-amber-800"
                >
                  <h4>Cảnh báo đối chiếu danh mục (vẫn cho phép import):</h4>
                  <div v-for="(w, idx) in dryRunResult.warnings" :key="idx">- {{ w }}</div>
                </div>
              </div>

              <!-- Bảng xem trước dữ liệu đã parse -->
              <DataTable
                v-if="parsedRows.length > 0"
                :value="parsedRows"
                paginator
                :rows="10"
                size="small"
                striped-rows
                responsive-layout="scroll"
              >
                <Column header="Nhóm HS" field="nhom_ho_so" />
                <Column header="Doanh nghiệp" field="don_vi_de_nghi_cnhq_vn" />
                <Column header="Tên sản phẩm" field="ten_san_pham_vn" />
                <Column header="Ký hiệu" field="ky_hieu" />
                <Column header="Hãng SX" field="hang_san_xuat_vn" />
                <Column header="PT" field="phuong_thuc_chung_nhan" />
                <Column header="Nguồn gốc" field="nguon_goc_nhap_khau_sxtn" />
                <Column header="Mã HS" field="ma_hs" />
                <Column header="QCVN" field="quy_chuan_ky_thuat" />
                <Column header="Ngày ĐK" field="ngay_dang_ky" />
              </DataTable>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>
  </div>
</template>
