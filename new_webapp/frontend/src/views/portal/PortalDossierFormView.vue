<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import Message from 'primevue/message'
import Tag from 'primevue/tag'
import ProgressBar from 'primevue/progressbar'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const route = useRoute()
const router = useRouter()
const toast = useToast()

const ALLOWED_EXTS = ['jpg', 'png', 'pdf', 'docx', 'xlsx']
const BLOCKED_EXTS = ['xls', 'doc', 'docm', 'xlsm']

const dossierId = computed(() => (route.params.id ? Number(route.params.id) : null))
const isEditMode = computed(() => Boolean(dossierId.value))

const loading = ref(false)
const saving = ref(false)
const importingXlsx = ref(false)
const uploadingFiles = ref(false)

const enterprise = ref({})
const billingUnits = ref([])
const contacts = ref([])
const catalogs = reactive({
  products: [],
  qcvns: [],
  manufacturers: [],
  labs: [],
  hsgom_options: [],
})
const maxTotalBytes = ref(150 * 1024 * 1024)

const currentStatus = ref('KH đăng ký mới')
const dossierMeta = ref(null)
const existingAttachments = ref([])
const stagedFiles = ref([]) // Tệp chờ upload khi tạo mới hồ sơ
const historyList = ref([])

const regionOptions = [
  { label: 'Miền Bắc (Trung tâm tại Hà Nội)', value: 'A' },
  { label: 'Miền Nam (Chi nhánh TP. Hồ Chí Minh)', value: 'B' },
  { label: 'Miền Trung (Chi nhánh Đà Nẵng)', value: 'C' },
]

const comboOptions = ['Không Combo', 'Combo 1 phần', 'Combo toàn phần']
const loaiHinhOptions = ['Chứng nhận mới', 'Chứng nhận mở rộng', 'Chứng nhận lại']
const htTraOptions = ['Trả trực tiếp', 'Chuyển phát nhanh / Bưu điện']
const ptOptions = [
  { label: 'Phương thức 3', value: '3' },
  { label: 'Phương thức 7', value: '7' },
]
const nguonGocOptions = ['Nhập khẩu', 'SXTN']

const form = reactive({
  ma_i: 'A',
  hinh_thuc_nop_hs: 'Nộp HS trực tuyến',
  loaihinh_dn_cnhq: 'Chứng nhận mới',
  tra_kq_tai: 'Trả KQ tại MB',
  hinh_thuc_tra: 'Trả trực tiếp',
  hinhthuc_combo: 'Không Combo',
  hsgom: [],
  dia_chi_danh_gia: '',
  ghichu: '',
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

function emptyProduct() {
  return {
    tensp_id: null,
    ten_san_pham_vn: '',
    ten_san_pham_en: '',
    ky_hieu: '',
    nhanhieu: '',
    thong_tin_bo_sung: '',
    ma_hs: '',
    hsx_id: null,
    hang_san_xuat_vn: '',
    hang_san_xuat_en: '',
    phuong_thuc_chung_nhan: '3',
    nguon_goc_nhap_khau_sxtn: 'Nhập khẩu',
    qcvn_list: [],
    factories: [{ nha_may_san_xuat: '', dia_chi_noi_san_xuat: '', loai_chung_chi: 'ISO 9001:2015', so_gcn_iso_pt1: '', ngay_cap_iso_pt1: '', ngay_het_han_iso_pt1: '', to_chuc_cap_iso_pt1: '' }],
    test_reports: [{ so_ket_qua_do_kiem: '', ngay_cap_ket_qua_do: '', ten_don_vi_do_kiem_vn: '', ten_don_vi_do_kiem_en: '', nguon_goc_sp_mau: '', serial_mau_san_pham_do_kiem: '' }],
    pt7_lot: {
      so_dang_ky_ktcl_pt7: '',
      ngay_xac_nhan_dang_ky_ktcl_pt7: '',
      so_luong_sp_cua_lo_hang_pt7: null,
      ghi_chu_thong_tin_lo_hang_pt7: '',
      docs: [{ doc_type: 'TKHQ', so_chung_tu: '', ngay_chung_tu: '' }],
    },
  }
}

const products = ref([emptyProduct()])

const canEditOnline = computed(() =>
  !isEditMode.value || currentStatus.value === 'KH đăng ký mới' || currentStatus.value === 'Chờ bổ sung hồ sơ'
)

const filteredContacts = computed(() => {
  if (!form.dn2_id) return contacts.value
  return contacts.value.filter((c) => Number(c.id2) === Number(form.dn2_id))
})

const usedAttachmentBytes = computed(() => {
  const existingSum = existingAttachments.value.reduce((s, a) => s + Number(a.file_size || 0), 0)
  const stagedSum = stagedFiles.value.reduce((s, f) => s + Number(f.size || 0), 0)
  return existingSum + stagedSum
})

const usedPercent = computed(() => {
  if (!maxTotalBytes.value) return 0
  return Math.min(100, Math.round((usedAttachmentBytes.value * 100) / maxTotalBytes.value))
})

function formatMb(bytes) {
  return (Number(bytes || 0) / (1024 * 1024)).toFixed(2)
}

function onRegionChange() {
  const city = form.ma_i === 'B' ? 'MN' : form.ma_i === 'C' ? 'MT' : 'MB'
  form.tra_kq_tai = `Trả KQ tại ${city}`
}

function onSelectDn2(val) {
  const found = billingUnits.value.find((b) => Number(b.id) === Number(val))
  if (found) {
    form.ten_don_vi_bao_phi = found.ten_don_vi_bao_phi || ''
    form.ma_so_dn_bao_phi = found.ma_so_dn_bao_phi || ''
    form.dia_chi_dkkd_don_vi_bao_phi = found.dia_chi_dkkd_don_vi_bao_phi || ''
    form.email_dvbp = found.email_dvbp || ''
  }
}

function onSelectDn3(val) {
  const found = contacts.value.find((c) => Number(c.id) === Number(val))
  if (found) {
    form.nguoi_lien_he = found.nguoi_lien_he || ''
    form.so_dien_thoai = found.so_dien_thoai || ''
    form.email_nlh = found.email_nlh || ''
    form.cccd = found.cccd || ''
  }
}

function onSelectProdTemplate(prod, tenspId) {
  const found = catalogs.products.find((x) => Number(x.id) === Number(tenspId))
  if (found) {
    prod.ten_san_pham_vn = found.ten_san_pham_vn || ''
    prod.ten_san_pham_en = found.ten_san_pham_en || ''
    if (found.qcvn) {
      prod.qcvn_list = String(found.qcvn).split(',').map((s) => s.trim()).filter(Boolean)
    }
  }
}

function onSelectHsx(prod, hsxId) {
  const found = catalogs.manufacturers.find((x) => Number(x.id) === Number(hsxId))
  if (found) {
    prod.hang_san_xuat_vn = found.hang_san_xuat_vn || ''
    prod.hang_san_xuat_en = found.hang_san_xuat_en || ''
  }
}

function onSelectLab(report, vnName) {
  const found = catalogs.labs.find((x) => x.ten_don_vi_do_kiem_vn === vnName)
  if (found) {
    report.ten_don_vi_do_kiem_en = found.ten_don_vi_do_kiem_en || ''
  }
}

function addProduct() {
  products.value.push(emptyProduct())
}

function removeProduct(idx) {
  if (products.value.length <= 1) return
  products.value.splice(idx, 1)
}

async function downloadInputTemplate() {
  try {
    await http.download('/portal/dossiers/input-template', {}, 'input.xlsx')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được file mẫu', detail: err?.message || '', life: 4000 })
  }
}

async function handleImportInputXlsx(event) {
  const inputEl = event.target
  const file = inputEl?.files?.[0]
  if (!file) return

  if (!file.name.toLowerCase().endsWith('.xlsx')) {
    toast.add({ severity: 'error', summary: 'Sai định dạng', detail: 'Vui lòng chọn file Excel .xlsx (mẫu input.xlsx).', life: 4000 })
    inputEl.value = ''
    return
  }

  const fd = new FormData()
  fd.append('file', file)
  importingXlsx.value = true
  try {
    const res = await http.post('/portal/dossiers/parse-input-xlsx', fd)
    const gen = res.general || {}
    if (gen.hinh_thuc_nop_hs) form.hinh_thuc_nop_hs = gen.hinh_thuc_nop_hs
    if (gen.hinhthuc_combo) form.hinhthuc_combo = gen.hinhthuc_combo
    if (gen.hsgom) {
      form.hsgom = String(gen.hsgom).split(',').map((s) => s.trim()).filter(Boolean)
    }
    if (gen.dia_chi_danh_gia) form.dia_chi_danh_gia = gen.dia_chi_danh_gia
    if (gen.ten_don_vi_bao_phi) form.ten_don_vi_bao_phi = gen.ten_don_vi_bao_phi
    if (gen.ma_so_dn_bao_phi) form.ma_so_dn_bao_phi = gen.ma_so_dn_bao_phi
    if (gen.dia_chi_dkkd_don_vi_bao_phi) form.dia_chi_dkkd_don_vi_bao_phi = gen.dia_chi_dkkd_don_vi_bao_phi
    if (gen.email_dvbp) form.email_dvbp = gen.email_dvbp
    if (gen.nguoi_lien_he) form.nguoi_lien_he = gen.nguoi_lien_he
    if (gen.so_dien_thoai) form.so_dien_thoai = gen.so_dien_thoai

    if (Array.isArray(res.products) && res.products.length > 0) {
      products.value = res.products.map((p) => ({
        ...emptyProduct(),
        ...p,
        factories: p.factories?.length ? p.factories : emptyProduct().factories,
        test_reports: p.test_reports?.length ? p.test_reports : emptyProduct().test_reports,
        pt7_lot: p.pt7_lot ? { ...emptyProduct().pt7_lot, ...p.pt7_lot } : emptyProduct().pt7_lot,
      }))
    }

    toast.add({
      severity: 'success',
      summary: 'Đã nạp dữ liệu từ input.xlsx',
      detail: `Đã điền ${products.value.length} dòng sản phẩm từ "${res.filename}". Vui lòng kiểm tra lại & tải tệp đính kèm trước khi gửi.`,
      life: 4500,
    })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không đọc được file input.xlsx', detail: err?.message || '', life: 5000 })
  } finally {
    importingXlsx.value = false
    inputEl.value = ''
  }
}

function validateAttachmentFiles(fileList) {
  const valid = []
  let projectedBytes = usedAttachmentBytes.value

  for (const file of fileList) {
    const name = file.name || ''
    const ext = name.includes('.') ? name.split('.').pop().toLowerCase() : ''
    if (BLOCKED_EXTS.includes(ext) || !ALLOWED_EXTS.includes(ext)) {
      toast.add({
        severity: 'error',
        summary: 'Định dạng tệp không hợp lệ',
        detail: `Tệp "${name}" bị từ chối. Chỉ chấp nhận: .jpg, .png, .pdf, .docx, .xlsx (tuyệt đối không nhận .xls, .doc, .docm, .xlsm).`,
        life: 5500,
      })
      continue
    }
    if (projectedBytes + file.size > maxTotalBytes.value) {
      toast.add({
        severity: 'error',
        summary: 'Vượt dung lượng 150 MB',
        detail: `Tệp "${name}" làm tổng dung lượng vượt quá ${formatMb(maxTotalBytes.value)} MB cho phép của 1 hồ sơ.`,
        life: 5500,
      })
      continue
    }
    projectedBytes += file.size
    valid.push(file)
  }
  return valid
}

async function handleSelectAttachments(event) {
  const inputEl = event.target
  const rawFiles = Array.from(inputEl?.files || [])
  inputEl.value = ''
  if (rawFiles.length === 0) return

  const accepted = validateAttachmentFiles(rawFiles)
  if (accepted.length === 0) return

  if (!isEditMode.value) {
    stagedFiles.value.push(...accepted)
    return
  }

  await uploadFilesToDossier(dossierId.value, accepted)
}

async function uploadFilesToDossier(targetId, filesToUpload) {
  if (!filesToUpload.length) return
  const fd = new FormData()
  filesToUpload.forEach((f) => fd.append('files[]', f))
  uploadingFiles.value = true
  try {
    const res = await http.post(`/portal/dossiers/${targetId}/attachments`, fd)
    if (Array.isArray(res.uploaded)) {
      existingAttachments.value.push(...res.uploaded)
    }
    toast.add({ severity: 'success', summary: 'Tải lên thành công', detail: res.message, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tải tệp đính kèm', detail: err?.message || '', life: 5000 })
  } finally {
    uploadingFiles.value = false
  }
}

async function removeAttachment(att, idx) {
  if (!isEditMode.value) {
    stagedFiles.value.splice(idx, 1)
    return
  }
  try {
    await http.delete(`/portal/dossiers/${dossierId.value}/attachments/${att.id}`)
    existingAttachments.value.splice(idx, 1)
    toast.add({ severity: 'info', summary: 'Đã xóa tệp đính kèm', life: 2500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không xóa được tệp', detail: err?.message || '', life: 4000 })
  }
}

async function downloadAttachment(att) {
  try {
    await http.download(`/portal/dossiers/${dossierId.value}/attachments/${att.id}/download`, {}, att.original_name)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được tệp', detail: err?.message || '', life: 4000 })
  }
}

async function submitForm(resubmit = false) {
  if (!form.ma_i) {
    toast.add({ severity: 'warn', summary: 'Thiếu miền tiếp nhận', detail: 'Vui lòng chọn 1 trong 3 miền.', life: 3500 })
    return
  }

  const payload = {
    ...form,
    resubmit,
    products: products.value.map((p) => ({
      ...p,
      pt7_lot: p.phuong_thuc_chung_nhan === '7' ? p.pt7_lot : null,
    })),
  }

  saving.value = true
  try {
    if (!isEditMode.value) {
      const res = await http.post('/portal/dossiers', payload)
      const newId = res.id
      if (stagedFiles.value.length > 0 && newId) {
        await uploadFilesToDossier(newId, stagedFiles.value)
        stagedFiles.value = []
      }
      toast.add({
        severity: 'success',
        summary: 'Đã nộp hồ sơ trực tuyến thành công',
        detail: `Mã theo dõi tạm: ${res.so_ho_so}. Trạng thái: KH đăng ký mới.`,
        life: 5000,
      })
      await router.replace({ name: 'portal-dossier-edit', params: { id: newId } })
      await loadExistingDossier(newId)
    } else {
      const res = await http.put(`/portal/dossiers/${dossierId.value}`, payload)
      toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4500 })
      await loadExistingDossier(dossierId.value)
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể lưu hồ sơ', detail: err?.message || '', life: 5000 })
  } finally {
    saving.value = false
  }
}

async function loadBootstrap() {
  const res = await http.get('/portal/dossiers/bootstrap')
  enterprise.value = res.enterprise || {}
  billingUnits.value = res.billing_units || []
  contacts.value = res.contacts || []
  catalogs.products = res.catalogs?.products || []
  catalogs.qcvns = res.catalogs?.qcvns || []
  catalogs.manufacturers = res.catalogs?.manufacturers || []
  catalogs.labs = res.catalogs?.labs || []
  catalogs.hsgom_options = res.catalogs?.hsgom_options || []
  if (res.upload_rules?.max_total_bytes) {
    maxTotalBytes.value = Number(res.upload_rules.max_total_bytes)
  }

  if (!isEditMode.value) {
    form.ten_don_vi_bao_phi = enterprise.value.don_vi_de_nghi_cnhq_vn || ''
    form.ma_so_dn_bao_phi = enterprise.value.ma_so_dn || ''
    form.dia_chi_dkkd_don_vi_bao_phi = enterprise.value.dia_chi_dang_ky_kinh_doanh || ''
    form.email_dvbp = enterprise.value.email_nhan_hoa_don || ''
  }
}

async function loadExistingDossier(id) {
  const res = await http.get(`/portal/dossiers/${id}`)
  const d = res.dossier || {}
  dossierMeta.value = d
  form.ma_i = d.ma_i || 'A'
  form.hinh_thuc_nop_hs = d.hinh_thuc_nop_hs || 'Nộp HS trực tuyến'
  form.loaihinh_dn_cnhq = d.loaihinh_dn_cnhq || 'Chứng nhận mới'
  form.tra_kq_tai = d.tra_kq_tai || 'Trả KQ tại MB'
  form.hinh_thuc_tra = d.hinh_thuc_tra || 'Trả trực tiếp'
  form.hinhthuc_combo = d.hinhthuc_combo || 'Không Combo'
  form.hsgom = d.hsgom ? String(d.hsgom).split(',').map((s) => s.trim()).filter(Boolean) : []
  form.dia_chi_danh_gia = d.dia_chi_danh_gia || ''
  form.ghichu = d.ghichu || ''
  form.dn2_id = d.dn2_id || null
  form.ten_don_vi_bao_phi = d.ten_don_vi_bao_phi || ''
  form.ma_so_dn_bao_phi = d.ma_so_dn_bao_phi || ''
  form.dia_chi_dkkd_don_vi_bao_phi = d.dia_chi_dkkd_don_vi_bao_phi || ''
  form.email_dvbp = d.email_dvbp || ''
  form.dn3_id = d.dn3_id || null
  form.nguoi_lien_he = d.nguoi_lien_he || ''
  form.so_dien_thoai = d.so_dien_thoai || ''
  form.email_nlh = d.email_nlh || ''
  form.cccd = d.cccd || ''

  const prods = res.products || []
  if (prods.length > 0) {
    currentStatus.value = prods[0].trang_thai || 'KH đăng ký mới'
    products.value = prods.map((p) => ({
      ...emptyProduct(),
      ...p,
      factories: p.factories?.length ? p.factories : emptyProduct().factories,
      test_reports: p.test_reports?.length ? p.test_reports : emptyProduct().test_reports,
      pt7_lot: p.pt7_lot ? { ...emptyProduct().pt7_lot, ...p.pt7_lot } : emptyProduct().pt7_lot,
    }))
  }
  existingAttachments.value = res.attachments || []
  historyList.value = res.history || []
  if (res.max_total_bytes) maxTotalBytes.value = Number(res.max_total_bytes)
}

async function init() {
  loading.value = true
  try {
    await loadBootstrap()
    if (isEditMode.value) {
      await loadExistingDossier(dossierId.value)
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được dữ liệu', detail: err?.message || '', life: 4500 })
  } finally {
    loading.value = false
  }
}

onMounted(init)
</script>

<template>
  <div class="space-y-4">
    <!-- Header -->
    <div class="bg-white border border-slate-200 rounded-xl p-4 flex flex-wrap items-center justify-between gap-3">
      <div>
        <div class="flex flex-wrap items-center gap-2">
          <h1 class="text-base font-bold text-slate-900">
            {{ isEditMode ? `Hồ sơ trực tuyến: ${dossierMeta?.so_ho_so || ''}` : 'Đăng ký nộp hồ sơ CNHQ trực tuyến' }}
          </h1>
          <Tag v-if="isEditMode" :value="currentStatus" :severity="currentStatus === 'Chờ bổ sung hồ sơ' ? 'danger' : 'info'" />
        </div>
        <p class="text-slate-500 mt-0.5">
          Thông tin doanh nghiệp được điền sẵn từ dữ liệu đã phê duyệt. Chọn 1 trong 3 miền để gửi hồ sơ về bộ phận Tiếp nhận tương ứng.
        </p>
      </div>
      <div class="flex flex-wrap items-center gap-2">
        <Button
          label="Tải mẫu input.xlsx"
          icon="pi pi-download"
          severity="success"
          outlined
          size="small"
          @click="downloadInputTemplate"
        />
        <label
          v-if="canEditOnline"
          class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded border border-sky-300 bg-sky-50 text-sky-800 hover:bg-sky-100 cursor-pointer"
        >
          <i class="pi pi-file-excel" />
          <span>{{ importingXlsx ? 'Đang đọc...' : 'Nạp từ input.xlsx' }}</span>
          <input type="file" accept=".xlsx" class="hidden" :disabled="importingXlsx" @change="handleImportInputXlsx" />
        </label>
        <Button
          label="Danh sách hồ sơ"
          icon="pi pi-arrow-left"
          severity="secondary"
          outlined
          size="small"
          @click="router.push({ name: 'portal-home' })"
        />
      </div>
    </div>

    <!-- Thông báo yêu cầu bổ sung (nếu bị trả lại) -->
    <Message v-if="isEditMode && currentStatus === 'Chờ bổ sung hồ sơ'" severity="error" :closable="false">
      <div class="space-y-1">
        <div class="font-semibold">Hồ sơ đang ở trạng thái "Chờ bổ sung hồ sơ" — Nội dung yêu cầu từ bộ phận Tiếp nhận:</div>
        <div class="whitespace-pre-line">{{ dossierMeta?.online_return_reason || 'Vui lòng kiểm tra lại thông tin và tài liệu đính kèm.' }}</div>
      </div>
    </Message>

    <!-- 1. Thông tin chung & Doanh nghiệp đã duyệt -->
    <div class="bg-white border border-slate-200 rounded-xl p-4 space-y-4">
      <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
        <div class="space-y-1">
          <label class="block font-semibold text-slate-700">Miền nộp hồ sơ (bắt buộc) *</label>
          <Select
            v-model="form.ma_i"
            :options="regionOptions"
            option-label="label"
            option-value="value"
            :disabled="!canEditOnline"
            class="w-full"
            @change="onRegionChange"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Loại hình ĐN CNHQ</label>
          <Select v-model="form.loaihinh_dn_cnhq" :options="loaiHinhOptions" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Hình thức Combo</label>
          <Select v-model="form.hinhthuc_combo" :options="comboOptions" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Hình thức trả kết quả</label>
          <Select v-model="form.hinh_thuc_tra" :options="htTraOptions" :disabled="!canEditOnline" class="w-full" />
        </div>
      </div>

      <!-- Khối thông tin doanh nghiệp đã phê duyệt (read-only) -->
      <div class="bg-slate-50 border border-slate-200 rounded-lg p-3 space-y-2">
        <div class="flex items-center justify-between">
          <span class="font-semibold text-slate-800">Thông tin Doanh nghiệp đã phê duyệt (tự động điền sẵn)</span>
          <Tag value="Đã duyệt" severity="success" />
        </div>
        <div class="grid grid-cols-1 md:grid-cols-3 gap-2 text-slate-700">
          <div class="md:col-span-2"><span class="text-slate-500">Đơn vị ĐN (VN):</span> <strong>{{ enterprise.don_vi_de_nghi_cnhq_vn }}</strong></div>
          <div><span class="text-slate-500">MST:</span> {{ enterprise.ma_so_dn || '-' }}</div>
          <div class="md:col-span-2"><span class="text-slate-500">Địa chỉ ĐKKD:</span> {{ enterprise.dia_chi_dang_ky_kinh_doanh || '-' }}</div>
          <div><span class="text-slate-500">Email hóa đơn:</span> {{ enterprise.email_nhan_hoa_don || '-' }}</div>
        </div>
      </div>

      <!-- Đơn vị báo phí & Người liên hệ -->
      <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
        <div class="space-y-1">
          <label class="block text-slate-600">Chọn Đơn vị báo phí đã lưu</label>
          <Select
            v-model="form.dn2_id"
            :options="billingUnits"
            option-label="ten_don_vi_bao_phi"
            option-value="id"
            show-clear
            :disabled="!canEditOnline || billingUnits.length === 0"
            placeholder="Mặc định dùng tên DN đề nghị..."
            class="w-full"
            @update:model-value="onSelectDn2"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Tên đơn vị báo phí</label>
          <InputText v-model="form.ten_don_vi_bao_phi" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">MST Đơn vị báo phí</label>
          <InputText v-model="form.ma_so_dn_bao_phi" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1 md:col-span-2">
          <label class="block text-slate-600">Địa chỉ ĐKKD Đơn vị báo phí</label>
          <InputText v-model="form.dia_chi_dkkd_don_vi_bao_phi" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Email Đơn vị báo phí</label>
          <InputText v-model="form.email_dvbp" :disabled="!canEditOnline" class="w-full" />
        </div>

        <div class="space-y-1">
          <label class="block text-slate-600">Chọn Người liên hệ đã lưu</label>
          <Select
            v-model="form.dn3_id"
            :options="filteredContacts"
            option-label="nguoi_lien_he"
            option-value="id"
            show-clear
            :disabled="!canEditOnline || filteredContacts.length === 0"
            placeholder="Chọn hoặc nhập tay..."
            class="w-full"
            @update:model-value="onSelectDn3"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Họ tên Người liên hệ</label>
          <InputText v-model="form.nguoi_lien_he" :disabled="!canEditOnline" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Số điện thoại liên hệ</label>
          <InputText v-model="form.so_dien_thoai" :disabled="!canEditOnline" class="w-full" />
        </div>

        <div class="space-y-1 md:col-span-2">
          <label class="block text-slate-600">Hồ sơ gồm (thành phần tài liệu)</label>
          <MultiSelect
            v-model="form.hsgom"
            :options="catalogs.hsgom_options"
            display="chip"
            :disabled="!canEditOnline"
            placeholder="Chọn các tài liệu có trong hồ sơ..."
            class="w-full"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Địa chỉ đánh giá (nếu có)</label>
          <InputText v-model="form.dia_chi_danh_gia" :disabled="!canEditOnline" class="w-full" />
        </div>
      </div>
    </div>

    <!-- 2. Danh sách sản phẩm -->
    <div class="bg-white border border-slate-200 rounded-xl p-4 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <h2 class="font-bold text-slate-800">Danh sách Sản phẩm đề nghị chứng nhận ({{ products.length }})</h2>
        <Button v-if="canEditOnline" label="Thêm sản phẩm" icon="pi pi-plus" size="small" @click="addProduct" />
      </div>

      <div v-for="(p, idx) in products" :key="idx" class="border border-slate-200 rounded-lg p-3 space-y-3 bg-slate-50/40">
        <div class="flex items-center justify-between border-b border-slate-200 pb-1.5">
          <span class="font-semibold text-slate-800">Sản phẩm #{{ idx + 1 }}</span>
          <Button
            v-if="canEditOnline && products.length > 1"
            icon="pi pi-trash"
            label="Xóa SP"
            severity="danger"
            text
            size="small"
            @click="removeProduct(idx)"
          />
        </div>

        <div class="grid grid-cols-1 md:grid-cols-3 gap-2.5">
          <div class="space-y-1">
            <label class="block text-slate-600">Chọn mẫu Tên sản phẩm</label>
            <Select
              v-model="p.tensp_id"
              :options="catalogs.products"
              option-label="ten_san_pham_vn"
              option-value="id"
              filter
              show-clear
              :disabled="!canEditOnline"
              placeholder="Tìm tên sản phẩm..."
              class="w-full"
              @update:model-value="(val) => onSelectProdTemplate(p, val)"
            />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Tên sản phẩm (VN) *</label>
            <InputText v-model="p.ten_san_pham_vn" :disabled="!canEditOnline" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Tên sản phẩm (EN)</label>
            <InputText v-model="p.ten_san_pham_en" :disabled="!canEditOnline" class="w-full" />
          </div>

          <div class="space-y-1">
            <label class="block text-slate-600">Ký hiệu / Model *</label>
            <InputText v-model="p.ky_hieu" :disabled="!canEditOnline" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Nhãn hiệu / Mã HS (XXXX.XX.XX)</label>
            <div class="grid grid-cols-2 gap-1.5">
              <InputText v-model="p.nhanhieu" placeholder="Nhãn hiệu" :disabled="!canEditOnline" class="w-full" />
              <InputText v-model="p.ma_hs" placeholder="8517.62.59" :disabled="!canEditOnline" class="w-full" />
            </div>
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Phương thức / Nguồn gốc</label>
            <div class="grid grid-cols-2 gap-1.5">
              <Select v-model="p.phuong_thuc_chung_nhan" :options="ptOptions" option-label="label" option-value="value" :disabled="!canEditOnline" class="w-full" />
              <Select v-model="p.nguon_goc_nhap_khau_sxtn" :options="nguonGocOptions" :disabled="!canEditOnline" class="w-full" />
            </div>
          </div>

          <div class="space-y-1">
            <label class="block text-slate-600">Chọn Hãng sản xuất</label>
            <Select
              v-model="p.hsx_id"
              :options="catalogs.manufacturers"
              option-label="hang_san_xuat_vn"
              option-value="id"
              filter
              show-clear
              :disabled="!canEditOnline"
              placeholder="Tìm hãng SX..."
              class="w-full"
              @update:model-value="(val) => onSelectHsx(p, val)"
            />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Hãng sản xuất (VN)</label>
            <InputText v-model="p.hang_san_xuat_vn" :disabled="!canEditOnline" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Quy chuẩn kỹ thuật (QCVN)</label>
            <MultiSelect v-model="p.qcvn_list" :options="catalogs.qcvns" filter display="chip" :disabled="!canEditOnline" class="w-full" />
          </div>
        </div>

        <!-- Nhà máy / ISO (dòng 1) & KQĐK (dòng 1) gọn gàng -->
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3 pt-1">
          <div class="bg-white border border-slate-200 rounded p-2.5 space-y-2">
            <div class="font-medium text-slate-700">Nhà máy sản xuất & Chứng chỉ ISO</div>
            <div v-for="(f, fi) in p.factories" :key="fi" class="grid grid-cols-2 gap-1.5">
              <InputText v-model="f.nha_may_san_xuat" placeholder="Tên nhà máy" :disabled="!canEditOnline" class="w-full" />
              <InputText v-model="f.so_gcn_iso_pt1" placeholder="Số chứng chỉ ISO" :disabled="!canEditOnline" class="w-full" />
              <InputText v-model="f.dia_chi_noi_san_xuat" placeholder="Địa chỉ nơi sản xuất" :disabled="!canEditOnline" class="col-span-2 w-full" />
              <InputText v-model="f.ngay_cap_iso_pt1" type="date" title="Ngày cấp ISO" :disabled="!canEditOnline" class="w-full" />
              <InputText v-model="f.ngay_het_han_iso_pt1" type="date" title="Ngày hết hạn ISO" :disabled="!canEditOnline" class="w-full" />
            </div>
          </div>

          <div class="bg-white border border-slate-200 rounded p-2.5 space-y-2">
            <div class="font-medium text-slate-700">Kết quả đo kiểm</div>
            <div v-for="(tr, ti) in p.test_reports" :key="ti" class="grid grid-cols-2 gap-1.5">
              <InputText v-model="tr.so_ket_qua_do_kiem" placeholder="Số KQĐK" :disabled="!canEditOnline" class="w-full" />
              <InputText v-model="tr.ngay_cap_ket_qua_do" type="date" title="Ngày cấp KQĐK" :disabled="!canEditOnline" class="w-full" />
              <Select
                v-model="tr.ten_don_vi_do_kiem_vn"
                :options="catalogs.labs"
                option-label="ten_don_vi_do_kiem_vn"
                option-value="ten_don_vi_do_kiem_vn"
                editable
                filter
                placeholder="Đơn vị đo kiểm"
                :disabled="!canEditOnline"
                class="w-full"
                @update:model-value="(val) => onSelectLab(tr, val)"
              />
              <InputText v-model="tr.serial_mau_san_pham_do_kiem" placeholder="Serial mẫu đo kiểm" :disabled="!canEditOnline" class="w-full" />
            </div>
          </div>
        </div>

        <!-- Thông tin lô hàng PT7 nếu chọn PT7 -->
        <div v-if="p.phuong_thuc_chung_nhan === '7'" class="bg-sky-50/70 border border-sky-200 rounded p-2.5 grid grid-cols-1 md:grid-cols-4 gap-2">
          <div class="space-y-1">
            <label class="block text-slate-600">Số ĐK KTCL (PT7)</label>
            <InputText v-model="p.pt7_lot.so_dang_ky_ktcl_pt7" :disabled="!canEditOnline" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Ngày XN ĐK KTCL</label>
            <InputText v-model="p.pt7_lot.ngay_xac_nhan_dang_ky_ktcl_pt7" type="date" :disabled="!canEditOnline" class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Số lượng SP lô hàng</label>
            <InputNumber v-model="p.pt7_lot.so_luong_sp_cua_lo_hang_pt7" :disabled="!canEditOnline" fluid />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-600">Ghi chú lô hàng PT7</label>
            <InputText v-model="p.pt7_lot.ghi_chu_thong_tin_lo_hang_pt7" :disabled="!canEditOnline" class="w-full" />
          </div>
        </div>
      </div>
    </div>

    <!-- 3. Tệp hồ sơ đính kèm (chỉ jpg, png, pdf, docx, xlsx <= 150MB) -->
    <div class="bg-white border border-slate-200 rounded-xl p-4 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <div>
          <h2 class="font-bold text-slate-800">Tài liệu hồ sơ gửi kèm</h2>
          <p class="text-xs text-slate-500">
            Chỉ chấp nhận 5 định dạng: <strong>.jpg, .png, .pdf, .docx, .xlsx</strong> (tuyệt đối không nhận .xls, .doc, .docm, .xlsm). Tổng dung lượng tối đa <strong>{{ formatMb(maxTotalBytes) }} MB</strong>.
          </p>
        </div>
        <div class="w-56 space-y-1">
          <div class="flex justify-between text-xs text-slate-600">
            <span>Đã dùng:</span>
            <strong>{{ formatMb(usedAttachmentBytes) }} / {{ formatMb(maxTotalBytes) }} MB</strong>
          </div>
          <ProgressBar :value="usedPercent" :show-value="false" style="height: 6px" />
        </div>
      </div>

      <div v-if="canEditOnline">
        <label class="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg border border-dashed border-sky-400 bg-sky-50/60 text-sky-800 hover:bg-sky-100 cursor-pointer">
          <i class="pi pi-upload" />
          <span>{{ uploadingFiles ? 'Đang tải tệp lên...' : 'Chọn tệp đính kèm (.jpg, .png, .pdf, .docx, .xlsx)' }}</span>
          <input
            type="file"
            multiple
            accept=".jpg,.png,.pdf,.docx,.xlsx"
            class="hidden"
            :disabled="uploadingFiles"
            @change="handleSelectAttachments"
          />
        </label>
      </div>

      <!-- Danh sách tệp đang chờ upload (khi tạo mới) -->
      <div v-if="!isEditMode && stagedFiles.length > 0" class="space-y-1.5">
        <div
          v-for="(f, idx) in stagedFiles"
          :key="idx"
          class="flex items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded px-3 py-2"
        >
          <div class="min-w-0">
            <span class="font-medium text-slate-800">{{ f.name }}</span>
            <span class="text-xs text-slate-500 ml-2">({{ formatMb(f.size) }} MB — chờ tải lên khi bấm Nộp hồ sơ)</span>
          </div>
          <Button icon="pi pi-trash" severity="danger" text size="small" @click="removeAttachment(null, idx)" />
        </div>
      </div>

      <!-- Danh sách tệp đã lưu trên Hosting / NAS -->
      <div v-if="existingAttachments.length > 0" class="space-y-1.5">
        <div
          v-for="(att, idx) in existingAttachments"
          :key="att.id"
          class="flex items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded px-3 py-2"
        >
          <div class="min-w-0 flex items-center gap-2">
            <Tag :value="att.file_ext?.toUpperCase()" severity="info" />
            <span class="font-medium text-slate-800 truncate">{{ att.original_name }}</span>
            <span class="text-xs text-slate-500">({{ formatMb(att.file_size) }} MB)</span>
          </div>
          <div class="flex items-center gap-1 shrink-0">
            <Button icon="pi pi-download" label="Tải về" text size="small" @click="downloadAttachment(att)" />
            <Button v-if="canEditOnline" icon="pi pi-trash" severity="danger" text size="small" @click="removeAttachment(att, idx)" />
          </div>
        </div>
      </div>
      <div v-else-if="isEditMode && stagedFiles.length === 0" class="text-slate-400 italic">
        Chưa có tệp đính kèm nào.
      </div>
    </div>

    <!-- Nút hành động -->
    <div v-if="canEditOnline" class="flex flex-wrap items-center justify-end gap-2">
      <Button
        v-if="currentStatus === 'Chờ bổ sung hồ sơ'"
        label="Lưu & Gửi lại hồ sơ bổ sung"
        icon="pi pi-send"
        severity="warn"
        :loading="saving"
        @click="submitForm(true)"
      />
      <Button
        v-else
        :label="isEditMode ? 'Lưu cập nhật hồ sơ' : 'Nộp hồ sơ trực tuyến'"
        icon="pi pi-check"
        :loading="saving"
        @click="submitForm(false)"
      />
    </div>
  </div>
</template>
