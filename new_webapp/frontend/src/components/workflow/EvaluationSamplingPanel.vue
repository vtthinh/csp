<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Textarea from 'primevue/textarea'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const props = defineProps({
  dossier: { type: Object, required: true },
  products: { type: Array, default: () => [] },
})

const emit = defineEmits(['updated'])
const toast = useToast()

const hasPt7 = computed(() => props.products.some((p) => String(p.phuong_thuc_chung_nhan) === '7'))

// ===== Đoàn đánh giá =====
const loadingEval = ref(false)
const savingEval = ref(false)
const exportingEval = ref('')
const staffList = ref([])

const evalForm = reactive({
  dia_chi_danh_gia: '',
  ngay_danh_gia: '',
  ngay_hoan_thanh_dg: '',
  truong_doan_id: null,
  thanh_vien_id: null,
  lai_xe_id: null,
  laixe: 'Không sử dụng xe Trung tâm',
  nguoi_de_xuat_id: null,
  phu_trach_bp_id: null,
  nguoi_dai_dien: '',
  dai_dien_lay_mau: '',
})

const evalDocButtons = [
  { code: 'pdx', label: 'Phiếu đề xuất (PĐX)' },
  { code: 'khdg', label: 'Kế hoạch ĐG (KHĐG)' },
  { code: 'qdct', label: 'QĐ cử đoàn (QĐCT)' },
  { code: 'bblv', label: 'Biên bản làm việc (BBLV)' },
  { code: 'bcdg', label: 'Báo cáo ĐG (BCĐG)' },
]

async function loadEvaluation() {
  loadingEval.value = true
  try {
    const data = await http.get(`/dossiers/${props.dossier.id}/evaluation`)
    staffList.value = data.staff || []
    const e = data.evaluation
    if (e) {
      evalForm.dia_chi_danh_gia = e.dia_chi_danh_gia || ''
      evalForm.ngay_danh_gia = e.ngay_danh_gia || ''
      evalForm.ngay_hoan_thanh_dg = e.ngay_hoan_thanh_dg || ''
      evalForm.truong_doan_id = e.truong_doan_id ? Number(e.truong_doan_id) : null
      evalForm.thanh_vien_id = e.thanh_vien_id ? Number(e.thanh_vien_id) : null
      evalForm.lai_xe_id = e.lai_xe_id ? Number(e.lai_xe_id) : null
      evalForm.laixe = e.laixe || 'Không sử dụng xe Trung tâm'
      evalForm.nguoi_de_xuat_id = e.nguoi_de_xuat_id ? Number(e.nguoi_de_xuat_id) : null
      evalForm.phu_trach_bp_id = e.phu_trach_bp_id ? Number(e.phu_trach_bp_id) : null
      evalForm.nguoi_dai_dien = e.nguoi_dai_dien || ''
      evalForm.dai_dien_lay_mau = e.dai_dien_lay_mau || ''
    } else {
      evalForm.dia_chi_danh_gia = props.dossier.dia_chi_dang_ky_kinh_doanh || ''
    }
  } catch {
    // ignore if no permission
  } finally {
    loadingEval.value = false
  }
}

async function saveEvaluation() {
  savingEval.value = true
  try {
    const res = await http.put(`/dossiers/${props.dossier.id}/evaluation`, { ...evalForm })
    toast.add({ severity: 'success', summary: 'Đã lưu Đoàn đánh giá', detail: res.message, life: 3000 })
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu Đoàn đánh giá', detail: err.message, life: 4500 })
  } finally {
    savingEval.value = false
  }
}

async function exportEvalDoc(docType) {
  exportingEval.value = docType
  try {
    const fname = await http.download(`/dossiers/${props.dossier.id}/exports/evaluation/${docType}`, {}, `${docType}_${props.dossier.id}.docx`)
    toast.add({ severity: 'success', summary: 'Đã xuất file Word', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất phiếu', detail: err.message, life: 4500 })
  } finally {
    exportingEval.value = ''
  }
}

// ===== Lấy mẫu PT7 (tbllaymau2) =====
const samples = ref([])
const pt7Products = ref([])
const savingSamples = ref(false)
const syncSerialsToReports = ref(false)
const quickPasteLo = ref('Lô hàng 1')
const quickPasteKyHieu = ref('')
const quickPasteSerials = ref('')
const exportingSampleDoc = ref('')

async function loadSampling() {
  if (!hasPt7.value) return
  try {
    const data = await http.get(`/dossiers/${props.dossier.id}/sampling-pt7`)
    samples.value = (data.samples || []).map((s) => ({
      id_lo_hang: s.id_lo_hang || 'Lô hàng 1',
      stt: s.stt || 1,
      ky_hieu: s.ky_hieu || '',
      serial: s.serial || '',
      ghi_chu: s.ghi_chu || '',
    }))
    pt7Products.value = data.pt7_products || []
    if (!quickPasteKyHieu.value && pt7Products.value.length > 0) {
      quickPasteKyHieu.value = pt7Products.value[0].ky_hieu || ''
    }
  } catch {
    // ignore
  }
}

function addSampleRow() {
  samples.value.push({
    id_lo_hang: quickPasteLo.value || 'Lô hàng 1',
    stt: samples.value.length + 1,
    ky_hieu: quickPasteKyHieu.value || '',
    serial: '',
    ghi_chu: '',
  })
}

function appendPastedSerials() {
  const lines = quickPasteSerials.value
    .split(/[\r\n,;]+/)
    .map((s) => s.trim())
    .filter(Boolean)
  if (lines.length === 0) return
  for (const serial of lines) {
    samples.value.push({
      id_lo_hang: quickPasteLo.value || 'Lô hàng 1',
      stt: samples.value.length + 1,
      ky_hieu: quickPasteKyHieu.value || '',
      serial,
      ghi_chu: '',
    })
  }
  quickPasteSerials.value = ''
}

async function saveSamples() {
  savingSamples.value = true
  try {
    const res = await http.put(`/dossiers/${props.dossier.id}/sampling-pt7`, {
      samples: samples.value,
      sync_serials_to_reports: syncSerialsToReports.value,
    })
    toast.add({ severity: 'success', summary: 'Đã lưu bảng lấy mẫu PT7', detail: res.message, life: 3500 })
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu lấy mẫu PT7', detail: err.message, life: 4500 })
  } finally {
    savingSamples.value = false
  }
}

async function exportSampleDoc(docType) {
  exportingSampleDoc.value = docType
  try {
    const fname = await http.download(`/dossiers/${props.dossier.id}/exports/sampling/${docType}`, {}, `${docType}_PT7_${props.dossier.id}.docx`)
    toast.add({ severity: 'success', summary: 'Đã xuất file Word PT7', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất file', detail: err.message, life: 4500 })
  } finally {
    exportingSampleDoc.value = ''
  }
}

onMounted(() => {
  loadEvaluation()
  loadSampling()
})
</script>

<template>
  <div class="space-y-5 pt-2">
    <!-- SECTION 1: ĐOÀN ĐÁNH GIÁ -->
    <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <h3 class="text-slate-800">1. Thông tin Đoàn đánh giá & Xuất 5 phiếu Word</h3>
        <Button
          v-permission="'evaluation.manage'"
          label="Lưu Đoàn đánh giá"
          icon="pi pi-save"
          size="small"
          :loading="savingEval"
          @click="saveEvaluation"
        />
      </div>

      <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
        <div class="space-y-1 md:col-span-2">
          <label class="block text-slate-600">Địa chỉ đánh giá</label>
          <InputText v-model="evalForm.dia_chi_danh_gia" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Người đại diện cơ sở</label>
          <InputText v-model="evalForm.nguoi_dai_dien" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Trưởng đoàn</label>
          <Select v-model="evalForm.truong_doan_id" :options="staffList" option-label="hoten" option-value="id" filter show-clear :loading="loadingEval" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Thành viên đoàn</label>
          <Select v-model="evalForm.thanh_vien_id" :options="staffList" option-label="hoten" option-value="id" filter show-clear class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Lái xe / Phương tiện</label>
          <Select v-model="evalForm.lai_xe_id" :options="staffList" option-label="hoten" option-value="id" filter show-clear placeholder="Không sử dụng xe Trung tâm" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Người đề xuất</label>
          <Select v-model="evalForm.nguoi_de_xuat_id" :options="staffList" option-label="hoten" option-value="id" filter show-clear class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Phụ trách bộ phận</label>
          <Select v-model="evalForm.phu_trach_bp_id" :options="staffList" option-label="hoten" option-value="id" filter show-clear class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Đại diện lấy mẫu (PT7)</label>
          <InputText v-model="evalForm.dai_dien_lay_mau" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ngày đánh giá</label>
          <InputText v-model="evalForm.ngay_danh_gia" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ngày hoàn thành đánh giá</label>
          <InputText v-model="evalForm.ngay_hoan_thanh_dg" type="date" class="w-full" />
        </div>
      </div>

      <div v-permission="'evaluation.manage'" class="flex flex-wrap items-center gap-2 pt-2 border-t border-slate-100">
        <span class="text-slate-500">Xuất biểu mẫu Word (.docx):</span>
        <Button
          v-for="doc in evalDocButtons"
          :key="doc.code"
          :label="doc.label"
          icon="pi pi-file-word"
          severity="secondary"
          outlined
          size="small"
          :loading="exportingEval === doc.code"
          @click="exportEvalDoc(doc.code)"
        />
      </div>
    </div>

    <!-- SECTION 2: LẤY MẪU PT7 (chỉ hiện khi có sản phẩm PT=7) -->
    <div v-if="hasPt7" class="border border-sky-200 bg-sky-50/30 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-sky-200 pb-2">
        <h3 class="text-sky-900">2. Bảng Lấy mẫu Phương thức 7 — {{ samples.length }} mẫu</h3>
        <div class="flex flex-wrap items-center gap-1.5">
          <Button
            v-permission="'sampling.manage'"
            label="Xuất BBLV PT7"
            icon="pi pi-file-word"
            severity="info"
            outlined
            size="small"
            :loading="exportingSampleDoc === 'bblv'"
            @click="exportSampleDoc('bblv')"
          />
          <Button
            v-permission="'sampling.manage'"
            label="Xuất BCĐG PT7"
            icon="pi pi-file-word"
            severity="info"
            outlined
            size="small"
            :loading="exportingSampleDoc === 'bcdg'"
            @click="exportSampleDoc('bcdg')"
          />
          <Button
            v-permission="'sampling.manage'"
            label="Lưu danh sách mẫu"
            icon="pi pi-save"
            size="small"
            :loading="savingSamples"
            @click="saveSamples"
          />
        </div>
      </div>

      <!-- Thêm nhanh hàng loạt serial -->
      <div v-permission="'sampling.manage'" class="grid grid-cols-1 md:grid-cols-12 gap-2 items-end bg-white border border-sky-200 rounded p-2.5">
        <div class="md:col-span-2 space-y-1">
          <label class="block text-slate-600">Tên lô hàng</label>
          <InputText v-model="quickPasteLo" class="w-full" />
        </div>
        <div class="md:col-span-3 space-y-1">
          <label class="block text-slate-600">Ký hiệu PT7</label>
          <Select
            v-model="quickPasteKyHieu"
            :options="pt7Products"
            option-label="ky_hieu"
            option-value="ky_hieu"
            editable
            placeholder="Chọn hoặc nhập ký hiệu..."
            class="w-full"
          />
        </div>
        <div class="md:col-span-5 space-y-1">
          <label class="block text-slate-600">Dán nhanh danh sách Serial/IMEI (mỗi dòng hoặc cách dấu phẩy)</label>
          <Textarea v-model="quickPasteSerials" rows="1" placeholder="3538396419108, 3538396419109..." class="w-full" />
        </div>
        <div class="md:col-span-2 flex gap-1 justify-end">
          <Button label="Thêm nhanh" icon="pi pi-plus" severity="info" size="small" @click="appendPastedSerials" />
          <Button icon="pi pi-plus-circle" severity="secondary" outlined size="small" title="Thêm 1 dòng trống" @click="addSampleRow" />
        </div>
      </div>

      <label v-permission="'sampling.manage'" class="flex items-center gap-2 text-slate-700 cursor-pointer">
        <Checkbox v-model="syncSerialsToReports" :binary="true" />
        <span>Tự động đồng bộ chuỗi Serial đã lấy vào Kết quả đo kiểm theo ký hiệu</span>
      </label>

      <div v-if="samples.length === 0" class="text-slate-500 text-center py-4 bg-white border border-slate-200 rounded">
        Chưa có dòng mẫu PT7 nào.
      </div>
      <div v-else class="space-y-1.5 max-h-80 overflow-y-auto">
        <div
          v-for="(s, idx) in samples"
          :key="idx"
          class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center bg-white border border-slate-200 rounded p-2"
        >
          <div class="md:col-span-1 text-slate-500">#{{ idx + 1 }}</div>
          <div class="md:col-span-2">
            <InputText v-model="s.id_lo_hang" placeholder="Lô hàng" class="w-full" />
          </div>
          <div class="md:col-span-3">
            <InputText v-model="s.ky_hieu" placeholder="Ký hiệu" class="w-full" />
          </div>
          <div class="md:col-span-3">
            <InputText v-model="s.serial" placeholder="Serial / IMEI" class="w-full" />
          </div>
          <div class="md:col-span-2">
            <InputText v-model="s.ghi_chu" placeholder="Ghi chú" class="w-full" />
          </div>
          <div class="md:col-span-1 flex justify-end">
            <Button
              v-permission="'sampling.manage'"
              icon="pi pi-trash"
              severity="danger"
              text
              rounded
              size="small"
              @click="samples.splice(idx, 1)"
            />
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
