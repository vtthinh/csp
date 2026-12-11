<script setup>
import { computed, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import QuymoPromptDialog from '@/components/billing/QuymoPromptDialog.vue'
import FeeReviewConfirmDialog from '@/components/workflow/FeeReviewConfirmDialog.vue'

const props = defineProps({
  dossier: { type: Object, required: true },
  products: { type: Array, default: () => [] },
  batches: { type: Array, default: () => [] },
  feeNotices: { type: Array, default: () => [] },
  quymoOptions: { type: Array, default: () => [] },
})

const emit = defineEmits(['updated'])
const toast = useToast()
const confirm = useConfirm()
const auth = useAuthStore()

function isBatchApprover(batch) {
  const uid = Number(auth.user?.id || 0)
  const uname = String(auth.user?.hoten || '').trim().toLowerCase()
  const appId = Number(batch?.nguoi_tham_dinh_2_id || 0)
  const appName = String(batch?.nguoi_tham_dinh_2 || '').trim().toLowerCase()
  return (appId > 0 && appId === uid) || (appName !== '' && uname !== '' && appName === uname)
}

const selectedProductIds = ref([])
const submitNote = ref('')
const issueTbp = ref(true)
const targetBatchId = ref(null)
const submittingTdnb = ref(false)
const missingRequiredFields = ref([])
const busyBatchId = ref(null)
const quymoPromptVisible = ref(false)
const quymoPromptReason = ref('')

// Modal kiểm tra & xác nhận phí bắt buộc trước khi chuyển mọi bước
const feeReviewVisible = ref(false)
const feeReviewSaving = ref(false)
const feeReviewData = ref(null)
const feeReviewConfig = reactive({
  title: '',
  subtitle: '',
  confirmLabel: 'Xác nhận & Chuyển bước',
  confirmSeverity: 'success',
  editable: false,
  askIssueDate: false,
  askReason: false,
  mode: 'submit_tdnb', // submit_tdnb | batch_step
  endpoint: '',
  payloadBase: {},
})

async function openFeeReviewForStep(batch, cfg) {
  const fn = feeNoticeOfBatch(batch.id)
  if (!fn || isFullCombo.value) {
    if (cfg.askIssueDate || cfg.askReason) {
      openActionModal({
        title: cfg.title,
        batchId: batch.id,
        endpoint: cfg.endpoint,
        payloadBase: { ...(cfg.payloadBase || {}), fee_confirmed: true },
        askIssueDate: Boolean(cfg.askIssueDate),
        confirmLabel: cfg.confirmLabel,
        severity: cfg.confirmSeverity || 'success',
      })
    } else {
      confirmQuick(batch.id, cfg.endpoint, cfg.title, cfg.fallbackMsg || `Xác nhận ${cfg.title}?`, { ...(cfg.payloadBase || {}), fee_confirmed: true })
    }
    return
  }

  busyBatchId.value = batch.id
  try {
    const res = await http.get(`/batches/${batch.id}/fee-notice`)
    feeReviewData.value = {
      so_thong_bao_nop_tien: res.fee_notice?.so_thong_bao_nop_tien || '',
      vat_rate: res.fee_notice?.vat_rate ?? res.settings?.fee_vat_rate ?? 10,
      items: res.items || [],
    }
    Object.assign(feeReviewConfig, {
      title: cfg.title,
      subtitle: cfg.subtitle || '',
      confirmLabel: cfg.confirmLabel || 'Xác nhận & Chuyển bước',
      confirmSeverity: cfg.confirmSeverity || 'success',
      editable: false,
      askIssueDate: Boolean(cfg.askIssueDate),
      askReason: Boolean(cfg.askReason),
      mode: 'batch_step',
      endpoint: cfg.endpoint,
      payloadBase: cfg.payloadBase || {},
    })
    feeReviewVisible.value = true
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được biểu phí', detail: err.message, life: 4500 })
  } finally {
    busyBatchId.value = null
  }
}

async function onFeeReviewConfirmed(confirmedPayload) {
  feeReviewSaving.value = true
  try {
    if (feeReviewConfig.mode === 'submit_tdnb') {
      const res = await http.post(`/dossiers/${props.dossier.id}/batches/submit-tdnb`, {
        product_ids: selectedProductIds.value,
        cap_tbp: true,
        target_batch_id: targetBatchId.value || null,
        reason: submitNote.value,
        fee_confirmed: true,
        vat_rate: confirmedPayload.vat_rate,
        fee_items: confirmedPayload.fee_items,
      })
      toast.add({
        severity: 'success',
        summary: res.merged ? 'Đã gộp vào đợt chung' : 'Đã chuyển TĐNB',
        detail: res.draft_tbp ? `${res.message} TBP dự thảo: ${res.draft_tbp}.` : res.message,
        life: 4500,
      })
      selectedProductIds.value = []
      submitNote.value = ''
      targetBatchId.value = null
      feeReviewVisible.value = false
      emit('updated')
    } else {
      const body = {
        ...feeReviewConfig.payloadBase,
        fee_confirmed: true,
        reason: confirmedPayload.reason || '',
      }
      if (feeReviewConfig.askIssueDate) {
        body.ngay_cap_gcn = confirmedPayload.ngay_cap_gcn
      }
      const res = await http.post(feeReviewConfig.endpoint, body)
      toast.add({ severity: 'success', summary: 'Thành công', detail: res.message || 'Đã chuyển trạng thái.', life: 4500 })
      feeReviewVisible.value = false
      emit('updated')
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 5000 })
    if (err?.status === 409) {
      feeReviewVisible.value = false
      emit('updated')
    }
  } finally {
    feeReviewSaving.value = false
  }
}

const isFullCombo = computed(() => String(props.dossier?.hinhthuc_combo || '').trim() === 'Combo toàn phần')
const mergeableStatuses = ['Đang xử lý', 'Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí']
const mergeableBatchOptions = computed(() => {
  const opts = [{ label: '+ Tạo đợt phê duyệt & số TBP dự thảo mới', value: null }]
  for (const b of props.batches) {
    if (!mergeableStatuses.includes(String(b.trang_thai || ''))) continue
    const fn = feeNoticeOfBatch(b.id)
    if (fn && Number(fn.is_draft) === 0) continue
    const cnt = productsOfBatch(b.id).length
    const tbpLabel = fn?.so_thong_bao_nop_tien ? ` · TBP: ${fn.so_thong_bao_nop_tien}` : ''
    opts.push({
      label: `Dùng chung Đợt ${b.batch_code} (${b.trang_thai} · ${cnt} SP${tbpLabel})`,
      value: Number(b.id),
    })
  }
  return opts
})

const eligibleStatuses = ['Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí']
const eligibleProducts = computed(() =>
  props.products.filter((p) => eligibleStatuses.includes(String(p.trang_thai || ''))),
)

function productsOfBatch(batchId) {
  return props.products.filter((p) => Number(p.batch_id) === Number(batchId))
}

function feeNoticeOfBatch(batchId) {
  return props.feeNotices.find((f) => Number(f.batch_id) === Number(batchId)) || null
}

function toggleAllEligible(checked) {
  selectedProductIds.value = checked ? eligibleProducts.value.map((p) => p.id) : []
}

async function submitTdnb() {
  if (selectedProductIds.value.length === 0) {
    toast.add({ severity: 'warn', summary: 'Chưa chọn sản phẩm', detail: 'Chọn ít nhất 1 sản phẩm để chuyển TĐNB.', life: 3500 })
    return
  }
  const willIssueTbp = !isFullCombo.value && Boolean(issueTbp.value)
  missingRequiredFields.value = []
  submittingTdnb.value = true
  try {
    if (willIssueTbp) {
      // Chỉ xem trước biểu phí (CHƯA đổi trạng thái), mở trang kiểm tra & xác nhận phí
      const preview = await http.post(`/dossiers/${props.dossier.id}/batches/preview-fee`, {
        product_ids: selectedProductIds.value,
        target_batch_id: targetBatchId.value || null,
      })
      const calc = preview.calculation || {}
      feeReviewData.value = {
        so_thong_bao_nop_tien: targetBatchId.value ? `Dự thảo gộp vào Đợt #${targetBatchId.value}` : 'TBP Dự thảo mới',
        vat_rate: calc.vat_rate ?? 10,
        items: calc.items || [],
      }
      Object.assign(feeReviewConfig, {
        title: 'Kiểm tra & Xác nhận Biểu phí trước khi chuyển TĐNB',
        subtitle: 'Trạng thái hồ sơ CHƯA thay đổi. Vui lòng kiểm tra (có thể chỉnh sửa đơn giá/số lượng) và tick xác nhận để thực sự chuyển sang Thẩm định nội bộ.',
        confirmLabel: 'Xác nhận phí & Chuyển TĐNB',
        confirmSeverity: 'success',
        editable: true,
        askIssueDate: false,
        askReason: false,
        mode: 'submit_tdnb',
        endpoint: '',
        payloadBase: {},
      })
      feeReviewVisible.value = true
      return
    }

    const res = await http.post(`/dossiers/${props.dossier.id}/batches/submit-tdnb`, {
      product_ids: selectedProductIds.value,
      cap_tbp: false,
      target_batch_id: targetBatchId.value || null,
      reason: submitNote.value,
      fee_confirmed: true,
    })
    toast.add({
      severity: 'success',
      summary: res.merged ? 'Đã gộp vào đợt chung' : 'Đã chuyển TĐNB',
      detail: res.message,
      life: 4500,
    })
    selectedProductIds.value = []
    submitNote.value = ''
    targetBatchId.value = null
    emit('updated')
  } catch (err) {
    if (err.code === 'MISSING_ENTERPRISE_QUYMO') {
      quymoPromptReason.value = err.message
      quymoPromptVisible.value = true
    } else if (err.code === 'MISSING_REQUIRED_FIELDS') {
      missingRequiredFields.value = Array.isArray(err.details?.missing_fields)
        ? err.details.missing_fields
        : [err.message]
      toast.add({ severity: 'error', summary: 'Thiếu dữ liệu bắt buộc', detail: err.message, life: 7000 })
    } else {
      toast.add({ severity: 'error', summary: 'Không thể chuyển TĐNB', detail: err.message, life: 5000 })
    }
  } finally {
    submittingTdnb.value = false
  }
}

async function onQuymoSavedAndRetry() {
  emit('updated')
  await submitTdnb()
}

// Generic Action Modal (Reason + optional ngay_cap_gcn)
const modalVisible = ref(false)
const modalSaving = ref(false)
const modalConfig = reactive({
  title: '',
  hint: '',
  batchId: null,
  endpoint: '',
  payloadBase: {},
  requireReason: false,
  askIssueDate: false,
  confirmLabel: 'Xác nhận',
  severity: 'primary',
})
const modalReason = ref('')
const modalIssueDate = ref(new Date().toISOString().slice(0, 10))

function openActionModal(cfg) {
  Object.assign(modalConfig, {
    title: cfg.title,
    hint: cfg.hint || '',
    batchId: cfg.batchId,
    endpoint: cfg.endpoint,
    payloadBase: cfg.payloadBase || {},
    requireReason: Boolean(cfg.requireReason),
    askIssueDate: Boolean(cfg.askIssueDate),
    confirmLabel: cfg.confirmLabel || 'Xác nhận',
    severity: cfg.severity || 'primary',
  })
  modalReason.value = ''
  modalIssueDate.value = new Date().toISOString().slice(0, 10)
  modalVisible.value = true
}

async function submitModalAction() {
  if (modalConfig.requireReason && !modalReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do thực hiện thao tác này.', life: 3500 })
    return
  }
  modalSaving.value = true
  try {
    const body = { ...modalConfig.payloadBase, reason: modalReason.value }
    if (modalConfig.askIssueDate) {
      body.ngay_cap_gcn = modalIssueDate.value
    }
    const res = await http.post(modalConfig.endpoint, body)
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message || 'Đã cập nhật trạng thái.', life: 4500 })
    modalVisible.value = false
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 5000 })
    if (err?.status === 409) {
      feeReviewVisible.value = false
      emit('updated')
    }
  } finally {
    modalSaving.value = false
  }
}

async function quickPost(batchId, endpoint, label, payload = {}) {
  busyBatchId.value = batchId
  try {
    const res = await http.post(endpoint, payload)
    toast.add({ severity: 'success', summary: label, detail: res.message || `Trạng thái: ${res.trang_thai}`, life: 3500 })
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
    if (err?.status === 409) {
      emit('updated')
    }
  } finally {
    busyBatchId.value = null
  }
}

function confirmQuick(batchId, endpoint, title, msg, payload = {}) {
  confirm.require({
    message: msg,
    header: title,
    icon: 'pi pi-check-circle',
    acceptLabel: 'Xác nhận',
    rejectLabel: 'Hủy',
    accept: () => quickPost(batchId, endpoint, title, payload),
  })
}

const APPROVED_BATCH_STATUSES = [
  'Cấp GCN, cấp TBP',
  'Cấp GCN, không cấp TBP',
  'Không cấp GCN, cấp TBP',
  'Không cấp GCN, không cấp TBP',
  'Đã phê duyệt',
]

function statusSeverity(st) {
  if (APPROVED_BATCH_STATUSES.includes(st) || st === 'Đã trả GCN' || st === 'Thẩm định nhất trí' || st === 'Đã nộp phí') return 'success'
  if (st === 'Chờ thẩm định' || st === 'Đang thẩm định' || st === 'Chờ phê duyệt nội bộ' || st === 'Chờ thẩm định tập trung' || st === 'Đang thẩm định tập trung' || st === 'Chờ nộp phí') return 'warn'
  if (st === 'Thẩm định chưa nhất trí' || st === 'Không phê duyệt' || st === 'Không nhất trí' || st === 'Dừng xử lý') return 'danger'
  return 'info'
}
</script>

<template>
  <div class="space-y-4 pt-2">
    <!-- Gom sản phẩm chuyển TĐNB -->
    <div v-permission="'batch.submit_tdnb'" class="border border-slate-200 rounded-lg p-3.5 space-y-3 bg-slate-50/50">
      <Message
        v-if="missingRequiredFields.length > 0"
        severity="error"
        closable
        @close="missingRequiredFields = []"
      >
        <div class="space-y-1">
          <div class="font-semibold">Chưa thể chuyển Thẩm định nội bộ vì còn thiếu các trường bắt buộc theo Cấu hình hệ thống:</div>
          <ul class="list-disc pl-5 space-y-0.5">
            <li v-for="(item, idx) in missingRequiredFields" :key="idx">{{ item }}</li>
          </ul>
        </div>
      </Message>
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 pb-2">
        <h3 class="text-slate-800">Tạo đợt / Chuyển Thẩm định nội bộ (TĐNB)</h3>
        <div v-if="eligibleProducts.length > 0" class="flex items-center gap-2">
          <Button
            label="Chọn tất cả SP hợp lệ"
            severity="secondary"
            text
            size="small"
            @click="toggleAllEligible(selectedProductIds.length !== eligibleProducts.length)"
          />
        </div>
      </div>

      <div v-if="eligibleProducts.length === 0" class="text-slate-500">
        Hiện không có sản phẩm nào đang ở trạng thái sẵn sàng chuyển TĐNB (Chờ xử lý / Đang xử lý / bị trả lại).
      </div>
      <div v-else class="space-y-3">
        <div class="space-y-1.5">
          <label
            v-for="p in eligibleProducts"
            :key="p.id"
            class="flex items-center gap-2.5 bg-white border border-slate-200 rounded px-3 py-2 cursor-pointer hover:border-sky-300"
          >
            <Checkbox v-model="selectedProductIds" :value="p.id" />
            <div class="min-w-0 flex-1 flex flex-wrap items-center gap-x-3 gap-y-0.5">
              <span class="text-slate-800">STT {{ p.stt }} — {{ p.ky_hieu }} ({{ p.ten_san_pham_vn }})</span>
              <span class="text-slate-500">
                PT{{ p.phuong_thuc_chung_nhan }} · QCVN: {{ p.quy_chuan_ky_thuat || 'Chưa có' }} · [{{ p.trang_thai }}]
              </span>
            </div>
          </label>
        </div>
        <div class="flex flex-wrap items-center gap-4">
          <div v-if="mergeableBatchOptions.length > 1" class="flex items-center gap-2">
            <span class="text-slate-600 whitespace-nowrap">Đợt phê duyệt &amp; TBP:</span>
            <Select
              v-model="targetBatchId"
              :options="mergeableBatchOptions"
              option-label="label"
              option-value="value"
              class="min-w-80"
            />
          </div>
          <label class="inline-flex items-center gap-2 text-slate-700 cursor-pointer">
            <Checkbox v-model="issueTbp" :binary="true" :disabled="isFullCombo" />
            <span>
              Cấp Thông báo nộp tiền (TBP) cho đợt này
              <span v-if="isFullCombo" class="text-slate-400">(Combo toàn phần — không cấp TBP)</span>
              <span v-else class="text-slate-500">(tự động tính phí dự thảo)</span>
            </span>
          </label>
        </div>
        <div class="flex flex-wrap items-center gap-2">
          <InputText v-model="submitNote" placeholder="Ghi chú gửi thẩm định (tùy chọn)..." class="flex-1 min-w-64" />
          <Button
            label="Chuyển TĐNB cho các SP đã chọn"
            icon="pi pi-send"
            size="small"
            :loading="submittingTdnb"
            :disabled="selectedProductIds.length === 0"
            @click="submitTdnb"
          />
        </div>
      </div>
    </div>

    <!-- Danh sách các Đợt phê duyệt -->
    <div class="space-y-3">
      <h3 class="text-slate-800">Danh sách Đợt phê duyệt trong hồ sơ ({{ batches.length }})</h3>
      <div v-if="batches.length === 0" class="border border-slate-200 rounded-lg p-6 text-center text-slate-500">
        Hồ sơ chưa có đợt đề nghị phê duyệt nào.
      </div>

      <div
        v-for="b in batches"
        :key="b.id"
        class="border border-slate-200 rounded-lg p-3.5 bg-white space-y-3"
      >
        <div class="flex flex-wrap items-start justify-between gap-2 border-b border-slate-100 pb-2">
          <div class="space-y-1">
            <div class="flex flex-wrap items-center gap-2">
              <h4 class="text-slate-900">Đợt {{ b.batch_code }}</h4>
              <Tag :value="b.trang_thai" :severity="statusSeverity(b.trang_thai)" />
              <Tag v-if="Number(b.is_read) === 0" value="Chưa đọc" severity="danger" />
            </div>
            <div class="text-slate-500">
              Lần chuyển TĐNB: {{ b.so_lan_chuyen_tdnb }} ·
              TĐTT: {{ b.nguoi_tham_dinh_2 || '-' }} ·
              Gửi TĐTT lúc: {{ b.time_gui_tdtt || '-' }} ·
              TBP: {{ feeNoticeOfBatch(b.id)?.so_thong_bao_nop_tien || 'Chưa có' }}
            </div>
          </div>

          <!-- Action buttons theo trạng thái đợt -->
          <div class="flex flex-wrap items-center gap-1.5">
            <!-- Mở đợt -->
            <Button
              v-if="['Chờ thẩm định', 'Chờ thẩm định tập trung'].includes(b.trang_thai)"
              label="Mở xử lý"
              icon="pi pi-envelope-open"
              severity="secondary"
              outlined
              size="small"
              :loading="busyBatchId === b.id"
              @click="quickPost(b.id, `/batches/${b.id}/open`, 'Đã mở xử lý đợt')"
            />

            <!-- Thu hồi gửi TĐNB (chỉ khi Chờ thẩm định — NTĐ chưa mở) -->
            <Button
              v-if="b.trang_thai === 'Chờ thẩm định'"
              v-permission="'batch.submit_tdnb'"
              label="Thu hồi gửi TĐNB"
              icon="pi pi-undo"
              severity="secondary"
              outlined
              size="small"
              @click="openActionModal({
                title: 'Thu hồi gửi Thẩm định nội bộ',
                batchId: b.id,
                endpoint: `/batches/${b.id}/revoke-tdnb`,
                requireReason: false,
                confirmLabel: 'Thu hồi về Đang xử lý',
              })"
            />

            <!-- TĐNB -->
            <Button
              v-if="['Chờ thẩm định', 'Đang thẩm định'].includes(b.trang_thai)"
              v-permission="'batch.review_tdnb'"
              label="TĐNB Nhất trí"
              icon="pi pi-check"
              severity="success"
              size="small"
              :loading="busyBatchId === b.id"
              @click="openFeeReviewForStep(b, {
                title: `Kiểm tra phí & Xác nhận TĐNB Nhất trí — Đợt ${b.batch_code}`,
                endpoint: `/batches/${b.id}/review-tdnb`,
                payloadBase: { decision: 'approve' },
                confirmLabel: 'Xác nhận phí & Nhất trí TĐNB',
                confirmSeverity: 'success',
                askReason: true,
                fallbackMsg: `Xác nhận Thẩm định nội bộ NHẤT TRÍ cho đợt ${b.batch_code}?`,
              })"
            />
            <Button
              v-if="['Chờ thẩm định', 'Đang thẩm định'].includes(b.trang_thai)"
              v-permission="'batch.review_tdnb'"
              label="Chưa nhất trí"
              icon="pi pi-times"
              severity="danger"
              outlined
              size="small"
              @click="openActionModal({
                title: 'TĐNB Chưa nhất trí',
                batchId: b.id,
                endpoint: `/batches/${b.id}/review-tdnb`,
                payloadBase: { decision: 'reject' },
                requireReason: true,
                confirmLabel: 'Trả lại NXL',
                severity: 'danger',
              })"
            />

            <!-- Chuyển PDNB -->
            <Button
              v-if="b.trang_thai === 'Thẩm định nhất trí'"
              v-permission="'batch.submit_pdnb'"
              label="Chuyển PDNB"
              icon="pi pi-arrow-right"
              size="small"
              :loading="busyBatchId === b.id"
              @click="openFeeReviewForStep(b, {
                title: `Kiểm tra phí & Chuyển Phê duyệt nội bộ — Đợt ${b.batch_code}`,
                endpoint: `/batches/${b.id}/submit-pdnb`,
                payloadBase: {},
                confirmLabel: 'Xác nhận phí & Chuyển PDNB',
                confirmSeverity: 'primary',
                askReason: true,
                fallbackMsg: `Trình Lãnh đạo đơn vị phê duyệt nội bộ đợt ${b.batch_code}?`,
              })"
            />

            <!-- Thu hồi gửi PDNB -->
            <Button
              v-if="b.trang_thai === 'Chờ phê duyệt nội bộ'"
              v-permission="'batch.revoke_pdnb'"
              label="Thu hồi gửi PDNB"
              icon="pi pi-undo"
              severity="secondary"
              outlined
              size="small"
              @click="openActionModal({
                title: 'Thu hồi gửi PDNB',
                batchId: b.id,
                endpoint: `/batches/${b.id}/revoke-pdnb`,
                requireReason: false,
                confirmLabel: 'Thu hồi về Đang xử lý',
              })"
            />

            <!-- LĐĐV Phê duyệt nội bộ -->
            <Button
              v-if="['Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ'].includes(b.trang_thai)"
              v-permission="'batch.approve_pdnb'"
              label="PDNB -> Chuyển TĐTT"
              icon="pi pi-check-circle"
              severity="success"
              size="small"
              :loading="busyBatchId === b.id"
              @click="openFeeReviewForStep(b, {
                title: `Kiểm tra phí & Phê duyệt nội bộ chuyển TĐTT — Đợt ${b.batch_code}`,
                endpoint: `/batches/${b.id}/approve-pdnb`,
                payloadBase: { decision: 'approve' },
                confirmLabel: 'Xác nhận phí & Chuyển TĐTT',
                confirmSeverity: 'success',
                askReason: true,
              })"
            />
            <Button
              v-if="['Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ'].includes(b.trang_thai)"
              v-permission="'batch.approve_pdnb'"
              label="Không phê duyệt"
              icon="pi pi-ban"
              severity="danger"
              outlined
              size="small"
              @click="openActionModal({
                title: 'Không phê duyệt nội bộ',
                batchId: b.id,
                endpoint: `/batches/${b.id}/approve-pdnb`,
                payloadBase: { decision: 'reject' },
                requireReason: true,
                confirmLabel: 'Trả lại NXL',
                severity: 'danger',
              })"
            />

            <!-- LĐĐV Thu hồi gửi TĐTT -->
            <Button
              v-if="b.trang_thai === 'Chờ thẩm định tập trung'"
              v-permission="'batch.revoke_tdtt'"
              label="Thu hồi gửi TĐTT"
              icon="pi pi-undo"
              severity="secondary"
              outlined
              size="small"
              @click="openActionModal({
                title: 'Thu hồi gửi TĐTT',
                batchId: b.id,
                endpoint: `/batches/${b.id}/revoke-tdtt`,
                confirmLabel: 'Thu hồi về Đang PDNB',
              })"
            />

            <!-- TĐTT Duyệt cấp số GCN/TBP nguyên tử -->
            <Button
              v-if="['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'].includes(b.trang_thai)"
              v-permission="'batch.approve_tdtt'"
              label="Duyệt cấp số GCN & TBP"
              icon="pi pi-verified"
              severity="success"
              size="small"
              :loading="busyBatchId === b.id"
              @click="openFeeReviewForStep(b, {
                title: `Kiểm tra phí & Phê duyệt TĐTT cấp số GCN/TBP — Đợt ${b.batch_code}`,
                subtitle: 'Vui lòng kiểm tra kỹ bảng tính phí TBP trước khi tick xác nhận. Sau khi xác nhận, hệ thống sẽ cấp số GCN & số TBP chính thức nguyên tử.',
                endpoint: `/batches/${b.id}/approve-tdtt`,
                payloadBase: { decision: 'approve' },
                askIssueDate: true,
                askReason: true,
                confirmLabel: 'Xác nhận phí & Cấp số GCN/TBP',
                confirmSeverity: 'success',
              })"
            />
            <Button
              v-if="['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'].includes(b.trang_thai)"
              v-permission="'batch.approve_tdtt'"
              label="Không nhất trí"
              icon="pi pi-times"
              severity="danger"
              outlined
              size="small"
              @click="openActionModal({
                title: 'TĐTT Không nhất trí',
                batchId: b.id,
                endpoint: `/batches/${b.id}/approve-tdtt`,
                payloadBase: { decision: 'reject' },
                requireReason: true,
                confirmLabel: 'Trả lại',
                severity: 'danger',
              })"
            />

            <!-- Chuyển chờ nộp phí -->
            <Button
              v-if="['Cấp GCN, cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt'].includes(b.trang_thai)"
              v-permission="'fee.send_payment_notice'"
              label="Chuyển Chờ nộp phí"
              icon="pi pi-wallet"
              severity="info"
              size="small"
              @click="confirmQuick(b.id, `/batches/${b.id}/send-payment-notice`, 'Chuyển Chờ nộp phí', `Chuyển đợt ${b.batch_code} sang trạng thái Chờ nộp phí?`)"
            />

            <!-- Thu hồi phê duyệt đã cấp số (chỉ người đã phê duyệt đợt này mới được thu hồi) -->
            <Button
              v-if="[...APPROVED_BATCH_STATUSES, 'Chờ nộp phí'].includes(b.trang_thai) && isBatchApprover(b)"
              v-permission="'batch.revoke_approval'"
              label="Thu hồi phê duyệt"
              icon="pi pi-history"
              severity="danger"
              outlined
              size="small"
              @click="openActionModal({
                title: 'Thu hồi phê duyệt đã cấp số',
                hint: 'Chỉ thu hồi được khi chưa có số GCN hoặc TBP lớn hơn được cấp trong cùng năm. Hệ thống sẽ trả GCN về tạm, trả TBP về dự thảo, lùi bộ đếm và đưa đợt về Đang xử lý.',
                batchId: b.id,
                endpoint: `/batches/${b.id}/revoke-approval`,
                requireReason: true,
                confirmLabel: 'Thu hồi phê duyệt',
                severity: 'danger',
              })"
            />

            <!-- Xác nhận Đã trả GCN -->
            <Button
              v-if="b.trang_thai === 'Đã nộp phí' || b.trang_thai === 'Cấp GCN, không cấp TBP' || (['Cấp GCN, cấp TBP', 'Đã phê duyệt'].includes(b.trang_thai) && dossier.hinhthuc_combo === 'Combo toàn phần')"
              v-permission="'certificate.deliver'"
              label="Xác nhận Đã trả GCN"
              icon="pi pi-send"
              severity="success"
              size="small"
              @click="openActionModal({
                title: 'Xác nhận Đã trả Giấy chứng nhận',
                hint: 'Kiểm tra tất cả sản phẩm cấp GCN trong đợt đã được gán số Serial phôi GCN.',
                batchId: b.id,
                endpoint: `/batches/${b.id}/deliver-certificate`,
                confirmLabel: 'Xác nhận Đã trả GCN',
                severity: 'success',
              })"
            />
          </div>
        </div>

        <!-- Sản phẩm trong đợt -->
        <DataTable :value="productsOfBatch(b.id)" size="small" striped-rows responsive-layout="scroll">
          <Column header="STT" field="stt" style="width: 55px" />
          <Column header="Sản phẩm & Ký hiệu">
            <template #body="{ data }">
              {{ data.ten_san_pham_vn }} — {{ data.ky_hieu }}
            </template>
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
                <span v-else-if="data.phuong_thuc_chung_nhan === '7'"> (Theo lô)</span>
              </span>
              <span v-else class="text-slate-400">-</span>
            </template>
          </Column>
          <Column header="Serial phôi">
            <template #body="{ data }">
              {{ data.certificate?.so_serial_phoi_gcn || '-' }}
            </template>
          </Column>
        </DataTable>
      </div>
    </div>

    <!-- Modal thao tác chuyển bước -->
    <Dialog v-model:visible="modalVisible" :header="modalConfig.title" modal :style="{ width: '480px' }">
      <div class="space-y-3">
        <Message v-if="modalConfig.hint" severity="info" :closable="false">{{ modalConfig.hint }}</Message>
        <div v-if="modalConfig.askIssueDate" class="space-y-1">
          <label class="block text-slate-600">Ngày cấp GCN & TBP *</label>
          <InputText v-model="modalIssueDate" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">
            Lý do / Ghi chú {{ modalConfig.requireReason ? '*' : '(tùy chọn)' }}
          </label>
          <Textarea v-model="modalReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="modalVisible = false" />
        <Button
          :label="modalConfig.confirmLabel"
          :severity="modalConfig.severity"
          size="small"
          :loading="modalSaving"
          @click="submitModalAction"
        />
      </template>
    </Dialog>

    <QuymoPromptDialog
      v-model:visible="quymoPromptVisible"
      :dossier="dossier"
      :quymo-options="quymoOptions"
      :reason-message="quymoPromptReason"
      @saved="onQuymoSavedAndRetry"
    />

    <FeeReviewConfirmDialog
      v-model:visible="feeReviewVisible"
      :title="feeReviewConfig.title"
      :subtitle="feeReviewConfig.subtitle"
      :confirm-label="feeReviewConfig.confirmLabel"
      :confirm-severity="feeReviewConfig.confirmSeverity"
      :loading="feeReviewSaving"
      :editable="feeReviewConfig.editable"
      :ask-issue-date="feeReviewConfig.askIssueDate"
      :ask-reason="feeReviewConfig.askReason"
      :fee-data="feeReviewData"
      @confirm="onFeeReviewConfirmed"
    />
  </div>
</template>
