<script setup>
import { computed, reactive, ref } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import InputText from 'primevue/inputtext'
import Textarea from 'primevue/textarea'
import Message from 'primevue/message'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const props = defineProps({
  dossier: { type: Object, required: true },
  products: { type: Array, default: () => [] },
})

const emit = defineEmits(['updated'])
const toast = useToast()
const auth = useAuthStore()

const statuses = computed(() => [...new Set(props.products.map((p) => String(p.trang_thai || '')))])

const canAssign = computed(() =>
  statuses.value.some((s) => ['Chờ phân công', 'Chờ xử lý', 'Đang xử lý', 'Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí', 'Thẩm định chưa nhất trí'].includes(s)),
)
const canRequestDeadline = computed(() =>
  statuses.value.some((s) => ['Chờ xử lý', 'Đang xử lý'].includes(s)),
)
const hasPendingDeadline = computed(() => statuses.value.includes('Chờ phê duyệt gia hạn xử lý'))
const canRequestTransfer = computed(() =>
  statuses.value.length > 0 && statuses.value.every((s) => s === 'Chờ phân công'),
)
const isWaitingStopApproval = computed(() => statuses.value.includes('Chờ phê duyệt dừng xử lý'))
const isStopped = computed(() => statuses.value.includes('Dừng xử lý'))
const isWaitingResumeApproval = computed(() => statuses.value.includes('Chờ phê duyệt tiếp tục xử lý'))
const canStop = computed(() =>
  statuses.value.length > 0 &&
  statuses.value.every((s) => ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí'].includes(s)),
)
const canApproveStopResume = computed(() => Boolean(auth.user?.can_approve_stop_resume))

// ===== Assign Dialog =====
const assignDialog = ref(false)
const assignSaving = ref(false)
const loadingStaff = ref(false)
const staffList = ref([])
const nxlStaffList = computed(() => staffList.value.filter((s) => Boolean(s.quyenxl)))
const ntdStaffList = computed(() => staffList.value.filter((s) => Boolean(s.quyentd)))
const assignForm = reactive({
  nguoi_xu_ly_id: null,
  nguoi_tham_dinh_id: null,
  deadline: '',
  ghi_chu: '',
})

async function openAssignDialog() {
  assignForm.nguoi_xu_ly_id = props.dossier.nguoi_xu_ly_id ? Number(props.dossier.nguoi_xu_ly_id) : null
  assignForm.nguoi_tham_dinh_id = props.dossier.nguoi_tham_dinh_id ? Number(props.dossier.nguoi_tham_dinh_id) : null
  assignForm.deadline = ''
  assignForm.ghi_chu = ''
  assignDialog.value = true

  loadingStaff.value = true
  try {
    const res = await http.get('/workflow/workload', { params: { ma_i: props.dossier.ma_i || '' } })
    staffList.value = res.staff || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được danh sách cán bộ', detail: err.message, life: 4000 })
  } finally {
    loadingStaff.value = false
  }
}

function staffOptionLabel(s) {
  return `${s.hoten} (NXL: ${s.active_nxl_count} | NTĐ: ${s.active_ntd_count})`
}

async function submitAssign() {
  if (!assignForm.nguoi_xu_ly_id || !assignForm.nguoi_tham_dinh_id) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Chọn đủ Người xử lý và Người thẩm định.', life: 3500 })
    return
  }
  if (assignForm.nguoi_xu_ly_id === assignForm.nguoi_tham_dinh_id) {
    toast.add({ severity: 'warn', summary: 'Trùng cán bộ', detail: 'Người xử lý và Người thẩm định không được trùng nhau.', life: 3500 })
    return
  }
  assignSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/assign`, { ...assignForm })
    toast.add({ severity: 'success', summary: 'Đã phân công xử lý', detail: res.message, life: 4000 })
    assignDialog.value = false
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi phân công', detail: err.message, life: 4500 })
  } finally {
    assignSaving.value = false
  }
}

// ===== Deadline Request / Decision =====
const deadlineReqDialog = ref(false)
const deadlineDecDialog = ref(false)
const deadlineSaving = ref(false)
const deadlineForm = reactive({ deadline_new: '', reason: '' })

function openDeadlineRequest() {
  deadlineForm.deadline_new = ''
  deadlineForm.reason = ''
  deadlineReqDialog.value = true
}

async function submitDeadlineRequest() {
  if (!deadlineForm.deadline_new || !deadlineForm.reason.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Nhập ngày gia hạn và lý do.', life: 3500 })
    return
  }
  deadlineSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/deadline/request`, { ...deadlineForm })
    toast.add({ severity: 'success', summary: 'Đã gửi đề nghị gia hạn', detail: res.message, life: 3500 })
    deadlineReqDialog.value = false
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi gia hạn', detail: err.message, life: 4500 })
  } finally {
    deadlineSaving.value = false
  }
}

function openDeadlineDecision() {
  deadlineForm.reason = ''
  deadlineDecDialog.value = true
}

async function submitDeadlineDecision(decision) {
  if (decision === 'reject' && !deadlineForm.reason.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do từ chối gia hạn.', life: 3500 })
    return
  }
  deadlineSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/deadline/decision`, {
      decision,
      reason: deadlineForm.reason,
    })
    toast.add({ severity: 'success', summary: 'Đã xử lý gia hạn', detail: res.message, life: 3500 })
    deadlineDecDialog.value = false
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    deadlineSaving.value = false
  }
}

// ===== Transfer Request =====
const transferDialog = ref(false)
const transferSaving = ref(false)
const transferForm = reactive({ target_ma_i: 'A', reason: '' })
const regionOptions = [
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
]

function openTransferRequest() {
  transferForm.target_ma_i = props.dossier.ma_i === 'A' ? 'B' : 'A'
  transferForm.reason = ''
  transferDialog.value = true
}

async function submitTransferRequest() {
  if (!transferForm.reason.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do luân chuyển.', life: 3500 })
    return
  }
  transferSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/transfer/request`, { ...transferForm })
    toast.add({ severity: 'success', summary: 'Đã gửi đề nghị', detail: res.message, life: 3500 })
    transferDialog.value = false
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi luân chuyển', detail: err.message, life: 4500 })
  } finally {
    transferSaving.value = false
  }
}

// ===== Stop / Resume (2-step approval) =====
const stopDialog = ref(false)
const stopDecDialog = ref(false)
const resumeDialog = ref(false)
const resumeDecDialog = ref(false)
const stopSaving = ref(false)
const stopReason = ref('')

async function submitStop() {
  if (!stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Bắt buộc nhập nội dung / lý do dừng xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/stop`, { reason: stopReason.value })
    toast.add({ severity: 'warn', summary: 'Đã gửi yêu cầu dừng xử lý', detail: res.message, life: 4000 })
    stopDialog.value = false
    stopReason.value = ''
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể gửi yêu cầu dừng', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

async function submitStopDecision(decision) {
  if (decision === 'reject' && !stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do từ chối dừng xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/stop/decision`, { decision, reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã xử lý yêu cầu dừng', detail: res.message, life: 4000 })
    stopDecDialog.value = false
    stopReason.value = ''
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi phê duyệt dừng', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

async function submitResume() {
  if (!stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Bắt buộc nhập nội dung đề nghị tiếp tục xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/resume`, { reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã gửi đề nghị tiếp tục xử lý', detail: res.message, life: 4000 })
    resumeDialog.value = false
    stopReason.value = ''
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể gửi đề nghị', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

async function submitResumeDecision(decision) {
  if (decision === 'reject' && !stopReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do từ chối tiếp tục xử lý.', life: 3500 })
    return
  }
  stopSaving.value = true
  try {
    const res = await http.post(`/dossiers/${props.dossier.id}/resume/decision`, { decision, reason: stopReason.value })
    toast.add({ severity: 'success', summary: 'Đã xử lý yêu cầu tiếp tục', detail: res.message, life: 4000 })
    resumeDecDialog.value = false
    stopReason.value = ''
    emit('updated')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi phê duyệt tiếp tục', detail: err.message, life: 4500 })
  } finally {
    stopSaving.value = false
  }
}

// ===== Export PĐG (chọn 1 hoặc nhiều SP) & ĐXPD =====
const exportingDoc = ref('')
const pdgDialog = ref(false)
const selectedPdgProductIds = ref([])

function openPdgDialog() {
  selectedPdgProductIds.value = (props.products || []).map((p) => p.id)
  pdgDialog.value = true
}

function toggleAllPdg(selectAll) {
  selectedPdgProductIds.value = selectAll ? (props.products || []).map((p) => p.id) : []
}

async function confirmExportPdg() {
  if (!selectedPdgProductIds.value.length) {
    toast.add({ severity: 'warn', summary: 'Chưa chọn sản phẩm', detail: 'Vui lòng chọn ít nhất 1 sản phẩm để xuất PĐG.', life: 3500 })
    return
  }
  exportingDoc.value = 'pdg'
  try {
    const ext = selectedPdgProductIds.value.length > 1 ? 'zip' : 'docx'
    const fallbackName = selectedPdgProductIds.value.length > 1
      ? `Bo_PDG_${props.dossier.id}.zip`
      : `Phieu_DGHS_${props.dossier.id}.docx`
    const fname = await http.download(
      `/dossiers/${props.dossier.id}/exports/pdg`,
      { product_ids: selectedPdgProductIds.value.join(',') },
      fallbackName,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất Phiếu đánh giá', detail: fname, life: 3500 })
    pdgDialog.value = false
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất PĐG', detail: err.message, life: 4500 })
  } finally {
    exportingDoc.value = ''
  }
}

async function exportDoc(type) {
  if (type === 'pdg') {
    openPdgDialog()
    return
  }
  exportingDoc.value = type
  try {
    const fname = await http.download(`/dossiers/${props.dossier.id}/exports/${type}`, {}, `${type}_${props.dossier.id}.docx`)
    toast.add({ severity: 'success', summary: 'Đã xuất file Word', detail: fname, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất file', detail: err.message, life: 4500 })
  } finally {
    exportingDoc.value = ''
  }
}
</script>

<template>
  <div class="bg-slate-50 border border-slate-200 rounded-lg px-3.5 py-2.5 flex flex-wrap items-center justify-between gap-2">
    <div class="flex flex-wrap items-center gap-2">
      <span class="text-slate-600">Quy trình xử lý:</span>
      <Tag v-for="st in statuses" :key="st" :value="st" severity="info" />
      <Tag
        v-if="dossier.deadline_new"
        :value="`Đề nghị gia hạn -> ${dossier.deadline_new}`"
        severity="warn"
      />
    </div>

    <div class="flex flex-wrap items-center gap-1.5">
      <Button
        v-if="canAssign"
        v-permission="'dossier.assign'"
        label="Giao xử lý / Phân công"
        icon="pi pi-user-plus"
        size="small"
        @click="openAssignDialog"
      />
      <Button
        v-if="canRequestDeadline"
        v-permission="'deadline.request'"
        label="Đề nghị gia hạn"
        icon="pi pi-calendar-plus"
        severity="warn"
        outlined
        size="small"
        @click="openDeadlineRequest"
      />
      <Button
        v-if="hasPendingDeadline"
        v-permission="'deadline.approve'"
        label="Duyệt gia hạn"
        icon="pi pi-calendar-clock"
        severity="warn"
        size="small"
        @click="openDeadlineDecision"
      />
      <Button
        v-if="canRequestTransfer"
        v-permission="'transfer.request'"
        label="Đề nghị luân chuyển"
        icon="pi pi-arrows-h"
        severity="secondary"
        outlined
        size="small"
        @click="openTransferRequest"
      />
      <Button
        v-permission="'dossier.export_pdg'"
        label="Xuất PĐG"
        icon="pi pi-file-word"
        severity="secondary"
        outlined
        size="small"
        :loading="exportingDoc === 'pdg'"
        @click="exportDoc('pdg')"
      />
      <Button
        v-permission="'dossier.export_pdg'"
        label="Xuất ĐXPD"
        icon="pi pi-file-word"
        severity="secondary"
        outlined
        size="small"
        :loading="exportingDoc === 'dxpd'"
        @click="exportDoc('dxpd')"
      />
      <Button
        v-if="canStop"
        v-permission="['dossier.stop', 'dossier.edit_detail']"
        label="Dừng xử lý"
        icon="pi pi-pause-circle"
        severity="danger"
        outlined
        size="small"
        @click="stopReason = ''; stopDialog = true"
      />
      <Button
        v-if="isWaitingStopApproval && canApproveStopResume"
        label="Duyệt dừng xử lý"
        icon="pi pi-check-square"
        severity="danger"
        size="small"
        @click="stopReason = ''; stopDecDialog = true"
      />
      <Button
        v-if="isStopped"
        v-permission="['dossier.resume', 'dossier.edit_detail']"
        label="Đề nghị tiếp tục xử lý"
        icon="pi pi-play-circle"
        severity="success"
        outlined
        size="small"
        @click="stopReason = ''; resumeDialog = true"
      />
      <Button
        v-if="isWaitingResumeApproval && canApproveStopResume"
        label="Duyệt tiếp tục xử lý"
        icon="pi pi-verified"
        severity="success"
        size="small"
        @click="stopReason = ''; resumeDecDialog = true"
      />
    </div>

    <!-- Dialog Giao xử lý -->
    <Dialog v-model:visible="assignDialog" header="Phân công / Giao xử lý hồ sơ" modal :style="{ width: '540px' }">
      <div class="space-y-3">
        <div class="space-y-1">
          <label class="block text-slate-600">Chuyên viên xử lý (NXL) *</label>
          <Select
            v-model="assignForm.nguoi_xu_ly_id"
            :options="nxlStaffList"
            :option-label="staffOptionLabel"
            option-value="id"
            filter
            :loading="loadingStaff"
            placeholder="Chọn chuyên viên xử lý..."
            class="w-full"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Cán bộ thẩm định nội bộ (NTĐ) *</label>
          <Select
            v-model="assignForm.nguoi_tham_dinh_id"
            :options="ntdStaffList"
            :option-label="staffOptionLabel"
            option-value="id"
            filter
            :loading="loadingStaff"
            placeholder="Chọn người thẩm định nội bộ..."
            class="w-full"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Hạn xử lý (để trống để tự động tính theo ngày làm việc &amp; Ngày nghỉ Lễ/Tết)</label>
          <InputText v-model="assignForm.deadline" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ghi chú giao việc</label>
          <InputText v-model="assignForm.ghi_chu" placeholder="Chỉ đạo / lưu ý (tùy chọn)..." class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="assignDialog = false" />
        <Button label="Xác nhận giao việc" icon="pi pi-check" size="small" :loading="assignSaving" @click="submitAssign" />
      </template>
    </Dialog>

    <!-- Dialog Đề nghị gia hạn -->
    <Dialog v-model:visible="deadlineReqDialog" header="Đề nghị gia hạn hạn xử lý" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <div class="text-slate-600">Hạn xử lý hiện tại: {{ dossier.deadline || 'Chưa có' }}</div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ngày hạn mới đề xuất *</label>
          <InputText v-model="deadlineForm.deadline_new" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Lý do xin gia hạn *</label>
          <Textarea v-model="deadlineForm.reason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="deadlineReqDialog = false" />
        <Button label="Gửi đề nghị" icon="pi pi-send" size="small" :loading="deadlineSaving" @click="submitDeadlineRequest" />
      </template>
    </Dialog>

    <!-- Dialog Duyệt gia hạn -->
    <Dialog v-model:visible="deadlineDecDialog" header="Phê duyệt / Từ chối gia hạn xử lý" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <Message severity="warn" :closable="false">
          Hạn hiện tại: {{ dossier.deadline || '-' }} → Đề xuất gia hạn tới: {{ dossier.deadline_new || '-' }}
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Ý kiến / Lý do (bắt buộc nếu từ chối)</label>
          <Textarea v-model="deadlineForm.reason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="deadlineDecDialog = false" />
        <Button label="Từ chối gia hạn" severity="danger" outlined size="small" :loading="deadlineSaving" @click="submitDeadlineDecision('reject')" />
        <Button label="Phê duyệt gia hạn" severity="success" size="small" :loading="deadlineSaving" @click="submitDeadlineDecision('approve')" />
      </template>
    </Dialog>

    <!-- Dialog Đề nghị luân chuyển -->
    <Dialog v-model:visible="transferDialog" header="Đề nghị luân chuyển hồ sơ giữa các miền" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <div class="text-slate-600">Miền hiện tại: Miền {{ dossier.ma_i }}</div>
        <div class="space-y-1">
          <label class="block text-slate-600">Miền đích đề xuất *</label>
          <Select v-model="transferForm.target_ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Lý do luân chuyển *</label>
          <Textarea v-model="transferForm.reason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="transferDialog = false" />
        <Button label="Gửi đề nghị" icon="pi pi-send" size="small" :loading="transferSaving" @click="submitTransferRequest" />
      </template>
    </Dialog>

    <!-- Dialog Yêu cầu Dừng xử lý -->
    <Dialog v-model:visible="stopDialog" header="Yêu cầu Dừng xử lý hồ sơ" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <Message severity="warn" :closable="false">
          Hồ sơ sẽ chuyển sang trạng thái <strong>Chờ phê duyệt dừng xử lý</strong>. Chỉ cán bộ có quyền phê duyệt (quyenpd) hoặc Giám đốc mới có quyền phê duyệt.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Nội dung / Lý do dừng xử lý *</label>
          <Textarea v-model="stopReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="stopDialog = false" />
        <Button label="Gửi phê duyệt dừng" severity="danger" size="small" :loading="stopSaving" @click="submitStop" />
      </template>
    </Dialog>

    <!-- Dialog Duyệt Dừng xử lý -->
    <Dialog v-model:visible="stopDecDialog" header="Phê duyệt / Từ chối Dừng xử lý" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <Message severity="info" :closable="false">
          Phê duyệt sẽ chuyển trạng thái sang <strong>Dừng xử lý</strong>. Từ chối sẽ trả hồ sơ về trạng thái trước đó.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Ý kiến / Lý do (bắt buộc khi từ chối)</label>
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
    <Dialog v-model:visible="resumeDialog" header="Đề nghị Tiếp tục xử lý hồ sơ" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <Message severity="info" :closable="false">
          Hồ sơ sẽ chuyển sang trạng thái <strong>Chờ phê duyệt tiếp tục xử lý</strong> để cán bộ có quyenpd hoặc Giám đốc phê duyệt.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Nội dung đề nghị tiếp tục xử lý *</label>
          <Textarea v-model="stopReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="resumeDialog = false" />
        <Button label="Gửi phê duyệt tiếp tục" severity="success" size="small" :loading="stopSaving" @click="submitResume" />
      </template>
    </Dialog>

    <!-- Dialog Duyệt Tiếp tục xử lý -->
    <Dialog v-model:visible="resumeDecDialog" header="Phê duyệt / Từ chối Tiếp tục xử lý" modal :style="{ width: '460px' }">
      <div class="space-y-3">
        <Message severity="info" :closable="false">
          Phê duyệt sẽ khôi phục hồ sơ về <strong>Đang xử lý</strong>. Từ chối sẽ giữ nguyên trạng thái <strong>Dừng xử lý</strong>.
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-600">Ý kiến / Lý do (bắt buộc khi từ chối)</label>
          <Textarea v-model="stopReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="resumeDecDialog = false" />
        <Button label="Từ chối" severity="danger" outlined size="small" :loading="stopSaving" @click="submitResumeDecision('reject')" />
        <Button label="Phê duyệt tiếp tục" severity="success" size="small" :loading="stopSaving" @click="submitResumeDecision('approve')" />
      </template>
    </Dialog>

    <!-- Dialog Chọn sản phẩm xuất Phiếu đánh giá (PĐG) -->
    <Dialog v-model:visible="pdgDialog" header="Chọn sản phẩm xuất Phiếu đánh giá hồ sơ (PĐG)" modal :style="{ width: '600px' }">
      <div class="space-y-3">
        <div class="flex items-center justify-between">
          <span class="text-slate-600">
            Đã chọn {{ selectedPdgProductIds.length }} / {{ products.length }} sản phẩm
            (1 SP tải file <code>.docx</code>, từ 2 SP trở lên tải file <code>.zip</code>)
          </span>
          <div class="flex items-center gap-1.5">
            <Button label="Chọn tất cả" text size="small" @click="toggleAllPdg(true)" />
            <Button label="Bỏ chọn" text severity="secondary" size="small" @click="toggleAllPdg(false)" />
          </div>
        </div>
        <div class="max-h-72 overflow-y-auto divide-y divide-slate-100 border border-slate-200 rounded-lg">
          <label
            v-for="p in products"
            :key="p.id"
            class="flex items-start gap-2.5 px-3 py-2 hover:bg-slate-50 cursor-pointer"
          >
            <Checkbox v-model="selectedPdgProductIds" :value="p.id" class="mt-0.5" />
            <div class="min-w-0 flex-1">
              <div class="text-slate-900">
                STT {{ p.stt }} — {{ p.ky_hieu }} ({{ p.ten_san_pham_vn }})
              </div>
              <div class="text-[12px] text-slate-500">
                PT{{ p.phuong_thuc_chung_nhan }} · Trạng thái: {{ p.trang_thai }}
                <span v-if="p.certificate?.so_gcn"> · GCN: {{ p.certificate.so_gcn }}</span>
              </div>
            </div>
          </label>
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="pdgDialog = false" />
        <Button
          label="Xuất PĐG"
          icon="pi pi-file-word"
          size="small"
          :loading="exportingDoc === 'pdg'"
          :disabled="selectedPdgProductIds.length === 0"
          @click="confirmExportPdg"
        />
      </template>
    </Dialog>
  </div>
</template>
