<script setup>
import { computed, reactive, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import Textarea from 'primevue/textarea'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import QuymoPromptDialog from '@/components/billing/QuymoPromptDialog.vue'

const props = defineProps({
  dossier: { type: Object, required: true },
  products: { type: Array, default: () => [] },
  batches: { type: Array, default: () => [] },
  quymoOptions: { type: Array, default: () => [] },
})

const emit = defineEmits(['updated'])
const toast = useToast()

function formatMoney(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}

// =========================================================================
// 1. BÁO GIÁ (FeeCalculatorService)
// =========================================================================
const loadingQuote = ref(false)
const exportingQuote = ref(false)
const quoteData = ref(null)
const quymoPromptVisible = ref(false)
const quymoPromptReason = ref('')
let pendingRetryAction = null

function openQuymoPrompt(reason, retryFn) {
  quymoPromptReason.value = reason
  pendingRetryAction = retryFn
  quymoPromptVisible.value = true
}

async function onQuymoSavedAndRetry() {
  emit('updated')
  if (typeof pendingRetryAction === 'function') {
    const fn = pendingRetryAction
    pendingRetryAction = null
    await fn()
  }
}

async function previewQuote() {
  loadingQuote.value = true
  try {
    quoteData.value = await http.post(`/dossiers/${props.dossier.id}/quote/preview`, {})
  } catch (err) {
    if (err.code === 'MISSING_ENTERPRISE_QUYMO') {
      openQuymoPrompt(err.message, previewQuote)
    } else {
      toast.add({ severity: 'error', summary: 'Không tính được báo giá', detail: err.message, life: 4500 })
    }
  } finally {
    loadingQuote.value = false
  }
}

async function exportQuoteDocx() {
  exportingQuote.value = true
  try {
    const fname = await http.download(`/dossiers/${props.dossier.id}/quote/export`, {}, `BaoGia_${props.dossier.id}.docx`)
    toast.add({ severity: 'success', summary: 'Đã xuất Thông báo giá', detail: fname, life: 3000 })
  } catch (err) {
    if (err.code === 'MISSING_ENTERPRISE_QUYMO') {
      openQuymoPrompt(err.message, exportQuoteDocx)
    } else {
      toast.add({ severity: 'error', summary: 'Lỗi xuất báo giá', detail: err.message, life: 4500 })
    }
  } finally {
    exportingQuote.value = false
  }
}

// =========================================================================
// 2. THÔNG BÁO NỘP TIỀN (TBP) THEO ĐỢT
// =========================================================================
const selectedBatchId = ref(null)
const loadingFee = ref(false)
const savingFee = ref(false)
const recalcFeeLoading = ref(false)
const exportingFee = ref(false)
const feeNotice = ref(null)
const feeSettings = ref(null)
const canEditFee = ref(false)
const feeLockReason = ref('')
const draftSnapshot = ref(null)
const hasChangedSinceApproval = ref(false)
const snapshotDialog = ref(false)
const feeForm = reactive({
  vat_rate: 10,
  ghi_chu_tbp: '',
  items: [],
})

const batchOptions = computed(() =>
  props.batches.map((b) => ({
    label: `Đợt ${b.batch_code} (${b.trang_thai})`,
    value: Number(b.id),
  })),
)

const computedSubtotal = computed(() =>
  feeForm.items.reduce((sum, it) => (it.is_active ? sum + Math.round(Number(it.dongia || 0) * Number(it.soluong || 0)) : sum), 0),
)
const computedVat = computed(() => Math.round(computedSubtotal.value * (Number(feeForm.vat_rate || 0) / 100)))
const computedTotal = computed(() => computedSubtotal.value + computedVat.value)

async function loadFeeNotice() {
  if (!selectedBatchId.value) {
    feeNotice.value = null
    feeForm.items = []
    return
  }
  loadingFee.value = true
  try {
    const data = await http.get(`/batches/${selectedBatchId.value}/fee-notice`)
    feeNotice.value = data.fee_notice
    feeSettings.value = data.settings
    canEditFee.value = Boolean(data.can_edit_fee)
    feeLockReason.value = data.fee_lock_reason || ''
    draftSnapshot.value = data.draft_snapshot || null
    hasChangedSinceApproval.value = Boolean(data.has_changed_since_approval)
    feeForm.vat_rate = data.fee_notice?.vat_rate ? Number(data.fee_notice.vat_rate) : Number(data.settings?.fee_vat_rate || 10)
    feeForm.ghi_chu_tbp = data.fee_notice?.ghi_chu_tbp || ''
    feeForm.items = (data.items || []).map((it, idx) => ({
      is_active: Boolean(it.is_active),
      stt: it.stt || String(idx + 1),
      loaiphi: it.loaiphi || '',
      dongia: it.dongia !== null && it.dongia !== undefined ? Number(it.dongia) : 0,
      soluong: it.soluong !== null && it.soluong !== undefined ? Number(it.soluong) : 0,
      ghichu: it.ghichu || '',
    }))
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được TBP', detail: err.message, life: 4000 })
  } finally {
    loadingFee.value = false
  }
}

async function recalculateFeeNotice() {
  if (!selectedBatchId.value) return
  recalcFeeLoading.value = true
  try {
    const res = await http.post(`/batches/${selectedBatchId.value}/fee-notice/recalculate`, {})
    toast.add({ severity: 'success', summary: 'Đã tính lại phí', detail: res.message, life: 3500 })
    await loadFeeNotice()
    emit('updated')
  } catch (err) {
    if (err.code === 'MISSING_ENTERPRISE_QUYMO') {
      openQuymoPrompt(err.message, recalculateFeeNotice)
    } else {
      toast.add({ severity: 'error', summary: 'Không thể tính lại phí', detail: err.message, life: 4500 })
    }
  } finally {
    recalcFeeLoading.value = false
  }
}

function addManualFeeRow() {
  feeForm.items.push({
    is_active: true,
    stt: String(feeForm.items.length + 1),
    loaiphi: '',
    dongia: 0,
    soluong: 1,
    ghichu: '',
  })
}

async function saveFeeNotice() {
  if (!selectedBatchId.value) return
  savingFee.value = true
  try {
    const res = await http.put(`/batches/${selectedBatchId.value}/fee-notice`, {
      vat_rate: Number(feeForm.vat_rate || 0),
      ghi_chu_tbp: feeForm.ghi_chu_tbp,
      items: feeForm.items,
    })
    toast.add({ severity: 'success', summary: 'Đã lưu TBP', detail: res.message, life: 3000 })
    await loadFeeNotice()
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu TBP', detail: err.message, life: 4500 })
  } finally {
    savingFee.value = false
  }
}

async function exportFeeNoticeDocx() {
  if (!selectedBatchId.value) return
  exportingFee.value = true
  try {
    const fname = await http.download(`/batches/${selectedBatchId.value}/fee-notice/export`, {}, `TBP_Dot_${selectedBatchId.value}.docx`)
    toast.add({ severity: 'success', summary: 'Đã xuất Word TBP', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất TBP', detail: err.message, life: 4500 })
  } finally {
    exportingFee.value = false
  }
}

// =========================================================================
// 3. XUẤT GIẤY CHỨNG NHẬN (MẪU CŨ / TT14-2026 / ZIP / PREVIEW)
// =========================================================================
const gcnTemplate = ref('auto')
const gcnTemplateOptions = [
  { label: 'Tự động theo ngày cấp (TT14/2026 từ 01/07/2026)', value: 'auto' },
  { label: 'Mẫu Thông tư 14/2026/TT-BKHCN', value: 'tt14' },
  { label: 'Mẫu hiện hành cũ', value: 'legacy' },
]
const exportingZip = ref(false)
const exportingGcnId = ref(null)
const previewDialog = ref(false)
const previewData = ref(null)

async function openGcnPreview(prod) {
  try {
    previewData.value = await http.get(`/certificates/${prod.id}/export`, {
      params: { format: 'preview', template: gcnTemplate.value },
    })
    previewDialog.value = true
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không xem trước được GCN', detail: err.message, life: 4000 })
  }
}

async function exportSingleGcn(prod) {
  exportingGcnId.value = prod.id
  try {
    const fname = await http.download(
      `/certificates/${prod.id}/export`,
      { template: gcnTemplate.value },
      `GCN_${prod.ky_hieu || prod.id}.docx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất GCN (.docx)', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất GCN', detail: err.message, life: 4500 })
  } finally {
    exportingGcnId.value = null
  }
}

async function exportAllGcnZip() {
  exportingZip.value = true
  try {
    const fname = await http.download(
      `/dossiers/${props.dossier.id}/certificates/export-zip`,
      { template: gcnTemplate.value },
      `GCN_BoHoSo_${props.dossier.id}.zip`,
    )
    toast.add({ severity: 'success', summary: 'Đã tải ZIP toàn bộ GCN', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất ZIP GCN', detail: err.message, life: 4500 })
  } finally {
    exportingZip.value = false
  }
}

watch(
  () => props.batches,
  (list) => {
    if (list.length > 0 && !selectedBatchId.value) {
      selectedBatchId.value = Number(list[0].id)
      loadFeeNotice()
    }
  },
  { immediate: true },
)
</script>

<template>
  <div class="space-y-5 pt-2">
    <!-- SECTION 1: BÁO GIÁ -->
    <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <h3 class="text-slate-800">1. Báo giá dịch vụ (FeeCalculatorService hợp nhất)</h3>
        <div class="flex items-center gap-2">
          <Button
            v-permission="'quote.export'"
            label="Tính xem trước Báo giá"
            icon="pi pi-calculator"
            severity="secondary"
            outlined
            size="small"
            :loading="loadingQuote"
            @click="previewQuote"
          />
          <Button
            v-permission="'quote.export'"
            label="Xuất Word Báo giá (.docx)"
            icon="pi pi-file-word"
            severity="info"
            size="small"
            :loading="exportingQuote"
            @click="exportQuoteDocx"
          />
        </div>
      </div>

      <div v-if="quoteData" class="space-y-2.5">
        <Message v-if="quoteData.calculation.is_full_combo" severity="info" :closable="false">
          Hồ sơ đang áp dụng hình thức Combo toàn phần (0 đồng, không phát hành TBP riêng).
        </Message>
        <DataTable v-else :value="quoteData.calculation.items" size="small" striped-rows>
          <Column header="STT" field="stt" style="width: 55px" />
          <Column header="Nội dung khoản phí" field="loaiphi" />
          <Column header="Đơn giá (đ)" style="width: 120px">
            <template #body="{ data }">{{ formatMoney(data.dongia) }}</template>
          </Column>
          <Column header="SL" field="soluong" style="width: 75px" />
          <Column header="Thành tiền (đ)" style="width: 135px">
            <template #body="{ data }">{{ formatMoney(data.thanhtien) }}</template>
          </Column>
          <Column header="Ghi chú" field="ghichu" />
        </DataTable>

        <div class="flex flex-wrap items-start justify-between gap-3 bg-slate-50 border border-slate-200 rounded p-2.5">
          <div class="text-slate-600 space-y-0.5">
            <div>TK thụ hưởng (3 miền): {{ quoteData.calculation.bank_account?.bank_name }}</div>
            <div>Chủ TK: {{ quoteData.calculation.bank_account?.account_name }} · STK: {{ quoteData.calculation.bank_account?.account_number || '(chưa cấu hình)' }}</div>
            <div>Chế độ PT7: {{ quoteData.calculation.pt7_mode }} · Phiên bản giá: {{ quoteData.calculation.pricing_version }}</div>
          </div>
          <div class="text-right space-y-0.5 text-slate-800">
            <div>Trước VAT: {{ formatMoney(quoteData.calculation.subtotal) }} đ</div>
            <div>VAT ({{ quoteData.calculation.vat_rate }}%): {{ formatMoney(quoteData.calculation.vat_amount) }} đ</div>
            <div class="text-sky-700">Tổng thanh toán: {{ formatMoney(quoteData.calculation.total_after_vat) }} đ</div>
            <div class="text-slate-500">({{ quoteData.calculation.total_in_words }})</div>
          </div>
        </div>
      </div>
    </div>

    <!-- SECTION 2: THÔNG BÁO NỘP TIỀN (TBP) -->
    <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <div class="flex flex-wrap items-center gap-2">
          <h3 class="text-slate-800">2. Thông báo nộp tiền (TBP) theo Đợt</h3>
          <Select
            v-if="batchOptions.length > 0"
            v-model="selectedBatchId"
            :options="batchOptions"
            option-label="label"
            option-value="value"
            class="w-72"
            @change="loadFeeNotice"
          />
          <Tag
            v-if="feeNotice"
            :value="feeNotice.is_draft ? `Dự thảo: ${feeNotice.so_thong_bao_nop_tien}` : `Chính thức: ${feeNotice.so_thong_bao_nop_tien}`"
            :severity="feeNotice.is_draft ? 'warn' : 'success'"
          />
          <Button
            v-if="draftSnapshot"
            :label="hasChangedSinceApproval ? 'Đối chiếu Dự thảo (Có thay đổi!)' : 'Đối chiếu bản Dự thảo lúc duyệt'"
            icon="pi pi-history"
            :severity="hasChangedSinceApproval ? 'warn' : 'secondary'"
            outlined
            size="small"
            @click="snapshotDialog = true"
          />
        </div>
        <div v-if="selectedBatchId" class="flex flex-wrap items-center gap-1.5">
          <Button
            v-if="canEditFee"
            v-permission="'fee.edit'"
            label="Tính lại tự động"
            icon="pi pi-refresh"
            severity="secondary"
            outlined
            size="small"
            :loading="recalcFeeLoading"
            @click="recalculateFeeNotice"
          />
          <Button
            v-if="canEditFee"
            v-permission="'fee.edit'"
            label="Thêm dòng phí"
            icon="pi pi-plus"
            severity="secondary"
            text
            size="small"
            @click="addManualFeeRow"
          />
          <Button
            v-if="canEditFee"
            v-permission="'fee.edit'"
            label="Lưu TBP"
            icon="pi pi-save"
            size="small"
            :loading="savingFee"
            @click="saveFeeNotice"
          />
          <Button
            v-permission="'fee.export'"
            label="Xuất Word TBP (.docx)"
            icon="pi pi-file-word"
            severity="info"
            outlined
            size="small"
            :loading="exportingFee"
            @click="exportFeeNoticeDocx"
          />
        </div>
      </div>

      <Message v-if="selectedBatchId && !canEditFee && feeLockReason" severity="warn" :closable="false">
        {{ feeLockReason }}
      </Message>

      <div v-if="batchOptions.length === 0" class="text-slate-500 py-3 text-center">
        Hồ sơ chưa có đợt phê duyệt nào. Chuyển sản phẩm sang TĐNB ở tab "Đợt phê duyệt" để khởi tạo TBP.
      </div>
      <div v-else class="space-y-3">
        <div v-if="feeNotice?.so_hoa_don" class="bg-emerald-50 border border-emerald-200 rounded p-2.5 text-emerald-800">
          Đã xác nhận nộp phí — Số hóa đơn VAT: {{ feeNotice.so_hoa_don }} | Ngày HĐ: {{ feeNotice.ngay_hoa_don }} | Hình thức: {{ feeNotice.thanhtoan || '-' }}
        </div>

        <div v-if="feeForm.items.length === 0" class="text-slate-500 text-center py-4 bg-slate-50 rounded border border-slate-200">
          Chưa có dòng phí chi tiết. Nhấn "Tính lại tự động" để sinh biểu phí chuẩn.
        </div>
        <div v-else class="space-y-1.5">
          <div
            v-for="(it, idx) in feeForm.items"
            :key="idx"
            class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center bg-slate-50 border border-slate-200 rounded p-2"
          >
            <div class="md:col-span-1 flex items-center gap-1.5">
              <Checkbox v-model="it.is_active" :binary="true" :disabled="!canEditFee" />
              <InputText v-model="it.stt" class="w-12" :disabled="!canEditFee" />
            </div>
            <div class="md:col-span-4">
              <InputText v-model="it.loaiphi" placeholder="Tên khoản phí" class="w-full" :disabled="!canEditFee" />
            </div>
            <div class="md:col-span-2">
              <InputText v-model="it.dongia" type="number" placeholder="Đơn giá" class="w-full" :disabled="!canEditFee" />
            </div>
            <div class="md:col-span-1">
              <InputText v-model="it.soluong" type="number" step="0.5" placeholder="SL" class="w-full" :disabled="!canEditFee" />
            </div>
            <div class="md:col-span-2 text-right text-slate-800 pr-1">
              {{ formatMoney(Math.round(Number(it.dongia || 0) * Number(it.soluong || 0))) }} đ
            </div>
            <div class="md:col-span-1">
              <InputText v-model="it.ghichu" placeholder="Ghi chú" class="w-full" :disabled="!canEditFee" />
            </div>
            <div class="md:col-span-1 flex justify-end">
              <Button
                v-if="canEditFee"
                v-permission="'fee.edit'"
                icon="pi pi-trash"
                severity="danger"
                text
                rounded
                size="small"
                @click="feeForm.items.splice(idx, 1)"
              />
            </div>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-12 gap-3 items-start">
          <div class="md:col-span-7 space-y-1">
            <label class="block text-slate-600">Ghi chú Thông báo nộp tiền</label>
            <Textarea v-model="feeForm.ghi_chu_tbp" rows="2" class="w-full" :disabled="!canEditFee" />
          </div>
          <div class="md:col-span-2 space-y-1">
            <label class="block text-slate-600">VAT (%)</label>
            <InputText v-model="feeForm.vat_rate" type="number" step="0.5" class="w-full" :disabled="!canEditFee" />
          </div>
          <div class="md:col-span-3 text-right space-y-0.5 pt-2">
            <div>Trước VAT: {{ formatMoney(computedSubtotal) }} đ</div>
            <div>VAT ({{ feeForm.vat_rate }}%): {{ formatMoney(computedVat) }} đ</div>
            <div class="text-sky-700">Tổng sau VAT: {{ formatMoney(computedTotal) }} đ</div>
          </div>
        </div>
      </div>
    </div>

    <!-- SECTION 3: XUẤT GIẤY CHỨNG NHẬN (MẪU CŨ / TT14-2026 / ZIP) -->
    <div class="border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <h3 class="text-slate-800">3. Xem trước & Xuất Giấy chứng nhận hợp quy (Mẫu cũ / TT14-2026)</h3>
        <div class="flex flex-wrap items-center gap-2">
          <Select
            v-model="gcnTemplate"
            :options="gcnTemplateOptions"
            option-label="label"
            option-value="value"
            class="w-72"
          />
          <Button
            v-permission="'certificate.export'"
            label="Tải toàn bộ GCN (.zip)"
            icon="pi pi-file-export"
            severity="success"
            size="small"
            :loading="exportingZip"
            @click="exportAllGcnZip"
          />
        </div>
      </div>

      <DataTable :value="products" size="small" striped-rows responsive-layout="scroll">
        <Column header="STT" field="stt" style="width: 55px" />
        <Column header="Sản phẩm & Ký hiệu">
          <template #body="{ data }">{{ data.ten_san_pham_vn }} — {{ data.ky_hieu }}</template>
        </Column>
        <Column header="PT" style="width: 65px">
          <template #body="{ data }">PT{{ data.phuong_thuc_chung_nhan }}</template>
        </Column>
        <Column header="Số GCN">
          <template #body="{ data }">
            <Tag
              v-if="data.certificate?.so_gcn"
              :value="data.certificate.so_gcn"
              :severity="Number(data.certificate.is_temp_gcn) === 0 ? 'success' : 'secondary'"
            />
          </template>
        </Column>
        <Column header="Ngày cấp / Hết hạn">
          <template #body="{ data }">
            <span v-if="data.certificate?.ngay_cap_gcn">
              {{ data.certificate.ngay_cap_gcn }}
              <span v-if="data.certificate.ngay_het_han_gcn"> → {{ data.certificate.ngay_het_han_gcn }}</span>
              <span v-else-if="data.phuong_thuc_chung_nhan === '7'"> (Lô hàng)</span>
            </span>
            <span v-else class="text-slate-400">Chưa cấp</span>
          </template>
        </Column>
        <Column header="Serial phôi">
          <template #body="{ data }">{{ data.certificate?.so_serial_phoi_gcn || '-' }}</template>
        </Column>
        <Column header="Xuất GCN" style="width: 195px">
          <template #body="{ data }">
            <div class="flex items-center gap-1">
              <Button
                v-permission="'certificate.export'"
                label="Xem trước"
                icon="pi pi-eye"
                severity="secondary"
                outlined
                size="small"
                @click="openGcnPreview(data)"
              />
              <Button
                v-permission="'certificate.export'"
                label=".docx"
                icon="pi pi-file-word"
                severity="info"
                size="small"
                :loading="exportingGcnId === data.id"
                @click="exportSingleGcn(data)"
              />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <!-- Dialog Xem trước Giấy chứng nhận -->
    <Dialog v-model:visible="previewDialog" header="Xem trước nội dung Giấy chứng nhận hợp quy" modal :style="{ width: '760px' }">
      <div v-if="previewData" class="space-y-3 bg-white border border-slate-200 rounded p-4">
        <div class="text-center space-y-1 border-b border-slate-200 pb-3">
          <h3>GIẤY CHỨNG NHẬN HỢP QUY</h3>
          <div class="text-slate-500">
            Mẫu áp dụng: {{ previewData.template_resolved === 'tt14' ? 'Thông tư 14/2026/TT-BKHCN' : 'Mẫu hiện hành' }}
          </div>
          <div class="text-sky-700">
            Số GCN: {{ previewData.product.certificate?.so_gcn || 'Chưa cấp' }} ·
            Serial phôi: {{ previewData.product.certificate?.so_serial_phoi_gcn || 'Chưa gán' }}
          </div>
        </div>
        <div class="grid grid-cols-1 md:grid-cols-2 gap-2.5 text-slate-700">
          <div><span class="text-slate-500">Đơn vị ĐN (VN):</span> {{ previewData.dossier.don_vi_de_nghi_cnhq_vn }}</div>
          <div><span class="text-slate-500">Đơn vị ĐN (EN):</span> {{ previewData.dossier.don_vi_de_nghi_cnhq_en || '-' }}</div>
          <div><span class="text-slate-500">Sản phẩm (VN):</span> {{ previewData.product.ten_san_pham_vn }}</div>
          <div><span class="text-slate-500">Sản phẩm (EN):</span> {{ previewData.product.ten_san_pham_en || '-' }}</div>
          <div><span class="text-slate-500">Ký hiệu / Nhãn hiệu:</span> {{ previewData.product.ky_hieu }} / {{ previewData.product.nhanhieu || '-' }}</div>
          <div><span class="text-slate-500">Mã HS / PT:</span> {{ previewData.product.ma_hs || '-' }} / PT{{ previewData.product.phuong_thuc_chung_nhan }}</div>
          <div class="md:col-span-2"><span class="text-slate-500">QCVN áp dụng:</span> {{ previewData.product.quy_chuan_ky_thuat || '-' }}</div>
          <div><span class="text-slate-500">Ngày cấp:</span> {{ previewData.product.certificate?.ngay_cap_gcn || 'Chưa cấp' }}</div>
          <div><span class="text-slate-500">Ngày hết hạn:</span> {{ previewData.product.certificate?.ngay_het_han_gcn || (previewData.product.phuong_thuc_chung_nhan === '7' ? 'Theo lô hàng (NULL)' : '-') }}</div>
          <div><span class="text-slate-500">Mã dấu CR (CODE):</span> {{ previewData.product.maquanly_code || 'Chưa cấp CODE' }}</div>
          <div><span class="text-slate-500">Lãnh đạo ký:</span> {{ previewData.signing_leader?.title_gcn }} {{ previewData.signing_leader?.name }}</div>
          <div class="md:col-span-2 text-slate-500 break-all">Link QR: {{ previewData.qr_url }}</div>
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="previewDialog = false" />
        <Button
          v-if="previewData?.product"
          label="Tải file Word (.docx)"
          icon="pi pi-file-word"
          size="small"
          @click="exportSingleGcn(previewData.product)"
        />
      </template>
    </Dialog>

    <!-- Modal đối chiếu bản Dự thảo TBP lưu lúc TĐTT phê duyệt -->
    <Dialog v-model:visible="snapshotDialog" modal header="Đối chiếu bản Dự thảo TBP lúc phê duyệt" :style="{ width: '48rem' }">
      <div v-if="draftSnapshot" class="space-y-3">
        <div
          class="p-2.5 rounded border"
          :class="hasChangedSinceApproval ? 'bg-amber-50 border-amber-200 text-amber-800' : 'bg-emerald-50 border-emerald-200 text-emerald-800'"
        >
          <span v-if="hasChangedSinceApproval">
            Cảnh báo: Bản TBP Chính thức hiện tại có khác biệt so với bản Dự thảo tại thời điểm TĐTT phê duyệt!
          </span>
          <span v-else>
            Khớp 100%: Bản TBP Chính thức hiện tại hoàn toàn trùng khớp với bản Dự thảo tại thời điểm TĐTT phê duyệt.
          </span>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 gap-2 text-slate-700 bg-slate-50 border border-slate-200 rounded p-2.5">
          <div><span class="text-slate-500">Số TBP Dự thảo:</span> {{ draftSnapshot.so_thong_bao_du_thao }}</div>
          <div><span class="text-slate-500">Số TBP Chính thức:</span> {{ draftSnapshot.so_thong_bao_chinh_thuc }}</div>
          <div><span class="text-slate-500">Người phê duyệt:</span> {{ draftSnapshot.approved_by || '-' }}</div>
          <div><span class="text-slate-500">Thời điểm chốt:</span> {{ draftSnapshot.captured_at || '-' }}</div>
          <div><span class="text-slate-500">Tổng sau VAT (Dự thảo lúc duyệt):</span> {{ formatMoney(draftSnapshot.tong_sau_vat) }} đ</div>
          <div><span class="text-slate-500">Tổng sau VAT (Hiện tại):</span> {{ formatMoney(feeNotice?.tong_sau_vat) }} đ</div>
        </div>

        <DataTable :value="draftSnapshot.items || []" size="small" striped-rows>
          <Column header="STT" field="stt" style="width: 60px" />
          <Column header="Khoản phí (bản Dự thảo lúc duyệt)" field="loaiphi" />
          <Column header="Đơn giá">
            <template #body="{ data }">{{ data.dongia !== null && data.dongia !== undefined ? formatMoney(data.dongia) : '' }}</template>
          </Column>
          <Column header="SL" field="soluong" style="width: 60px" />
          <Column header="Thành tiền">
            <template #body="{ data }">{{ data.thanhtien !== null && data.thanhtien !== undefined ? formatMoney(data.thanhtien) : '' }}</template>
          </Column>
          <Column header="Trạng thái" style="width: 90px">
            <template #body="{ data }">
              <Tag :value="data.is_active ? 'Tính phí' : 'Bỏ tick'" :severity="data.is_active ? 'success' : 'secondary'" />
            </template>
          </Column>
        </DataTable>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="snapshotDialog = false" />
      </template>
    </Dialog>

    <QuymoPromptDialog
      v-model:visible="quymoPromptVisible"
      :dossier="dossier"
      :quymo-options="quymoOptions"
      :reason-message="quymoPromptReason"
      @saved="onQuymoSavedAndRetry"
    />
  </div>
</template>
