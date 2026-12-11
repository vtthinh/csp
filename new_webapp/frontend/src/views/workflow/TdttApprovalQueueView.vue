<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Dialog from 'primevue/dialog'
import Textarea from 'primevue/textarea'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import FeeReviewConfirmDialog from '@/components/workflow/FeeReviewConfirmDialog.vue'

const router = useRouter()
const toast = useToast()
const auth = useAuthStore()

function isBatchApprover(row) {
  const uid = Number(auth.user?.id || 0)
  const uname = String(auth.user?.hoten || '').trim().toLowerCase()
  const appId = Number(row?.nguoi_tham_dinh_2_id || 0)
  const appName = String(row?.nguoi_tham_dinh_2 || '').trim().toLowerCase()
  return (appId > 0 && appId === uid) || (appName !== '' && uname !== '' && appName === uname)
}

const loading = ref(false)
const items = ref([])
const totalRecords = ref(0)
const pendingCount = ref(0)

const filters = reactive({
  trang_thai: 'pending',
  ma_i: '',
  q: '',
  page: 1,
  per_page: 25,
})

const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
  { label: 'Khác (Q)', value: 'Q' },
]

// Modal duyệt / từ chối / thu hồi
const modalVisible = ref(false)
const modalSaving = ref(false)
const modalMode = ref('approve') // approve | reject | revoke
const modalTarget = ref(null)
const modalDate = ref(new Date().toISOString().slice(0, 10))
const modalReason = ref('')

async function loadQueue() {
  loading.value = true
  try {
    const { data, meta } = await http.get('/approvals/tdtt-queue', {
      withMeta: true,
      params: { ...filters },
    })
    items.value = data?.items || []
    pendingCount.value = data?.pending_count ?? 0
    totalRecords.value = meta?.total ?? items.value.length
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được hàng đợi TĐTT', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

function setStatusTab(val) {
  filters.trang_thai = val
  filters.page = 1
  loadQueue()
}

function searchNow() {
  filters.page = 1
  loadQueue()
}

function onPage(ev) {
  filters.page = (ev.page ?? 0) + 1
  filters.per_page = ev.rows ?? 25
  loadQueue()
}

async function openForProcessing(row) {
  try {
    await http.post(`/batches/${row.batch_id}/open`, {})
    toast.add({ severity: 'info', summary: 'Đã mở xử lý', detail: `Đợt ${row.batch_code} -> Đang thẩm định tập trung`, life: 3000 })
    await loadQueue()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  }
}

const feeReviewVisible = ref(false)
const feeReviewSaving = ref(false)
const feeReviewData = ref(null)
const feeReviewTarget = ref(null)

async function openDecisionModal(row, mode) {
  if (mode === 'approve' && row.so_thong_bao_nop_tien) {
    feeReviewTarget.value = row
    try {
      const res = await http.get(`/batches/${row.batch_id}/fee-notice`)
      feeReviewData.value = {
        so_thong_bao_nop_tien: res.fee_notice?.so_thong_bao_nop_tien || row.so_thong_bao_nop_tien,
        vat_rate: res.fee_notice?.vat_rate ?? res.settings?.fee_vat_rate ?? 10,
        items: res.items || [],
      }
      feeReviewVisible.value = true
      return
    } catch (err) {
      toast.add({ severity: 'error', summary: 'Không tải được biểu phí', detail: err.message, life: 4500 })
      return
    }
  }
  modalTarget.value = row
  modalMode.value = mode
  modalDate.value = new Date().toISOString().slice(0, 10)
  modalReason.value = ''
  modalVisible.value = true
}

async function onFeeReviewApprove(payload) {
  if (!feeReviewTarget.value) return
  feeReviewSaving.value = true
  try {
    const res = await http.post(`/batches/${feeReviewTarget.value.batch_id}/approve-tdtt`, {
      decision: 'approve',
      ngay_cap_gcn: payload.ngay_cap_gcn,
      reason: payload.reason || '',
      fee_confirmed: true,
    })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 5000 })
    feeReviewVisible.value = false
    await loadQueue()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 5000 })
  } finally {
    feeReviewSaving.value = false
  }
}

async function submitDecision() {
  if (!modalTarget.value) return
  if ((modalMode.value === 'reject' || modalMode.value === 'revoke') && !modalReason.value.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do trước khi xác nhận.', life: 3500 })
    return
  }

  modalSaving.value = true
  try {
    const bid = modalTarget.value.batch_id
    let res
    if (modalMode.value === 'approve') {
      res = await http.post(`/batches/${bid}/approve-tdtt`, {
        decision: 'approve',
        ngay_cap_gcn: modalDate.value,
        reason: modalReason.value,
        fee_confirmed: true,
      })
    } else if (modalMode.value === 'reject') {
      res = await http.post(`/batches/${bid}/approve-tdtt`, {
        decision: 'reject',
        reason: modalReason.value,
      })
    } else {
      res = await http.post(`/batches/${bid}/revoke-approval`, {
        reason: modalReason.value,
      })
    }
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 5000 })
    modalVisible.value = false
    await loadQueue()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 5000 })
  } finally {
    modalSaving.value = false
  }
}

const APPROVED_STATUSES = [
  'Cấp GCN, cấp TBP',
  'Cấp GCN, không cấp TBP',
  'Không cấp GCN, cấp TBP',
  'Không cấp GCN, không cấp TBP',
  'Đã phê duyệt',
]

function statusSeverity(st) {
  if (APPROVED_STATUSES.includes(st) || st === 'Đã trả GCN' || st === 'Đã nộp phí') return 'success'
  if (st === 'Chờ thẩm định tập trung' || st === 'Đang thẩm định tập trung' || st === 'Chờ nộp phí') return 'warn'
  if (st === 'Không nhất trí') return 'danger'
  return 'info'
}

onMounted(() => loadQueue())
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Thẩm định tập trung & Cấp số GCN / TBP nguyên tử</h1>
        <p class="text-slate-500 mt-0.5">
          Phê duyệt tập trung toàn quốc, khóa bộ đếm nguyên tử (FOR UPDATE) đảm bảo 0 trùng số và 0 lủng số GCN/TBP.
        </p>
      </div>
      <Button
        icon="pi pi-refresh"
        label="Tải lại"
        severity="secondary"
        outlined
        size="small"
        :loading="loading"
        @click="loadQueue"
      />
    </div>

    <!-- Filter pills & search -->
    <div class="bg-white border border-slate-200 rounded-lg p-3 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div class="flex flex-wrap items-center gap-1.5">
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.trang_thai === 'pending' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setStatusTab('pending')"
          >
            Chờ / Đang TĐTT ({{ pendingCount }})
          </button>
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.trang_thai === 'approved' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setStatusTab('approved')"
          >
            Đã phê duyệt / Đã cấp số
          </button>
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.trang_thai === 'all' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setStatusTab('all')"
          >
            Tất cả các đợt
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <Select
            v-model="filters.ma_i"
            :options="regionOptions"
            option-label="label"
            option-value="value"
            class="w-40"
            @change="searchNow"
          />
          <InputText
            v-model="filters.q"
            placeholder="Tìm số HS, DN, mã đợt, số TBP..."
            class="w-64"
            @keyup.enter="searchNow"
          />
          <Button label="Tìm" icon="pi pi-search" size="small" @click="searchNow" />
        </div>
      </div>

      <DataTable
        :value="items"
        :loading="loading"
        lazy
        paginator
        :rows="filters.per_page"
        :total-records="totalRecords"
        :rows-per-page-options="[15, 25, 50]"
        striped-rows
        size="small"
        responsive-layout="scroll"
        @page="onPage"
      >
        <template #empty>
          <div class="text-center py-8 text-slate-500">Không có đợt phê duyệt nào trong hàng đợi này.</div>
        </template>

        <Column header="Hồ sơ & Đợt" style="min-width: 170px">
          <template #body="{ data }">
            <button
              type="button"
              class="text-sky-700 hover:underline text-left cursor-pointer"
              @click="router.push({ name: 'dossier-detail', params: { id: data.dossier_id } })"
            >
              {{ data.so_ho_so }}
            </button>
            <div class="text-slate-500">Đợt: {{ data.batch_code }} · Miền {{ data.ma_i }}</div>
            <div v-if="data.time_gui_tdtt" class="text-slate-400">Gửi: {{ data.time_gui_tdtt }}</div>
          </template>
        </Column>

        <Column header="Doanh nghiệp" style="min-width: 200px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-2">{{ data.don_vi_de_nghi_cnhq_vn }}</div>
            <div class="text-slate-500">NXL: {{ data.nguoi_xu_ly || '-' }}</div>
          </template>
        </Column>

        <Column header="Sản phẩm & PT" style="min-width: 180px">
          <template #body="{ data }">
            <div>{{ data.product_count }} SP (PT: {{ data.methods_summary || '-' }})</div>
            <div class="text-slate-500 line-clamp-1" :title="data.ky_hieu_summary">{{ data.ky_hieu_summary }}</div>
          </template>
        </Column>

        <Column header="Trạng thái" style="min-width: 165px">
          <template #body="{ data }">
            <Tag :value="data.trang_thai" :severity="statusSeverity(data.trang_thai)" />
          </template>
        </Column>

        <Column header="Số GCN & TBP đã cấp" style="min-width: 185px">
          <template #body="{ data }">
            <div v-if="data.gcn_numbers" class="text-emerald-700 line-clamp-2" :title="data.gcn_numbers">
              GCN ({{ data.official_gcn_count }}): {{ data.gcn_numbers }}
            </div>
            <div v-else class="text-slate-400">Chưa cấp GCN</div>
            <div v-if="data.so_thong_bao_nop_tien" class="text-slate-600">
              TBP: {{ data.so_thong_bao_nop_tien }}
            </div>
          </template>
        </Column>

        <Column header="Thao tác" style="min-width: 235px">
          <template #body="{ data }">
            <div class="flex flex-wrap items-center gap-1">
              <Button
                icon="pi pi-folder-open"
                severity="secondary"
                text
                rounded
                size="small"
                title="Xem chi tiết hồ sơ"
                @click="router.push({ name: 'dossier-detail', params: { id: data.dossier_id } })"
              />
              <Button
                v-if="data.trang_thai === 'Chờ thẩm định tập trung'"
                v-permission="'batch.approve_tdtt'"
                label="Mở"
                icon="pi pi-envelope-open"
                severity="secondary"
                outlined
                size="small"
                @click="openForProcessing(data)"
              />
              <Button
                v-if="['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'].includes(data.trang_thai)"
                v-permission="'batch.approve_tdtt'"
                label="Cấp GCN/TBP"
                icon="pi pi-verified"
                severity="success"
                size="small"
                @click="openDecisionModal(data, 'approve')"
              />
              <Button
                v-if="['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'].includes(data.trang_thai)"
                v-permission="'batch.approve_tdtt'"
                icon="pi pi-times"
                severity="danger"
                outlined
                size="small"
                title="Không nhất trí"
                @click="openDecisionModal(data, 'reject')"
              />
              <Button
                v-if="[...APPROVED_STATUSES, 'Chờ nộp phí'].includes(data.trang_thai) && isBatchApprover(data)"
                v-permission="'batch.revoke_approval'"
                label="Thu hồi PD"
                icon="pi pi-history"
                severity="danger"
                outlined
                size="small"
                @click="openDecisionModal(data, 'revoke')"
              />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <!-- Modal Phê duyệt / Từ chối / Thu hồi -->
    <Dialog
      v-model:visible="modalVisible"
      :header="
        modalMode === 'approve'
          ? 'Phê duyệt TĐTT & Cấp số GCN / TBP nguyên tử'
          : modalMode === 'reject'
            ? 'TĐTT Không nhất trí'
            : 'Thu hồi phê duyệt đã cấp số'
      "
      modal
      :style="{ width: '500px' }"
    >
      <div v-if="modalTarget" class="space-y-3">
        <div class="text-slate-700">
          Hồ sơ {{ modalTarget.so_ho_so }} — Đợt {{ modalTarget.batch_code }} ({{ modalTarget.product_count }} sản phẩm)
        </div>
        <Message v-if="modalMode === 'approve'" severity="info" :closable="false">
          Cấp số GCN chính thức (PT3: +5 năm - 1 ngày, PT7: NULL theo lô) và số Thông báo phí chính thức bằng khóa hàng FOR UPDATE.
        </Message>
        <Message v-if="modalMode === 'revoke'" severity="warn" :closable="false">
          Chỉ thu hồi được khi chưa có số GCN hoặc TBP lớn hơn được cấp trong cùng năm. Hệ thống sẽ thu hồi số GCN/TBP về tạm/dự thảo, lùi bộ đếm và đưa đợt về "Đang xử lý".
        </Message>
        <div v-if="modalMode === 'approve'" class="space-y-1">
          <label class="block text-slate-600">Ngày cấp GCN & TBP *</label>
          <InputText v-model="modalDate" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">
            {{ modalMode === 'approve' ? 'Ghi chú (tùy chọn)' : 'Lý do bắt buộc *' }}
          </label>
          <Textarea v-model="modalReason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="modalVisible = false" />
        <Button
          :label="modalMode === 'approve' ? 'Phê duyệt & Cấp số' : modalMode === 'reject' ? 'Trả lại' : 'Xác nhận Thu hồi'"
          :severity="modalMode === 'approve' ? 'success' : 'danger'"
          size="small"
          :loading="modalSaving"
          @click="submitDecision"
        />
      </template>
    </Dialog>

    <FeeReviewConfirmDialog
      v-model:visible="feeReviewVisible"
      :title="`Kiểm tra phí & Phê duyệt TĐTT — Đợt ${feeReviewTarget?.batch_code || ''}`"
      subtitle="Vui lòng kiểm tra kỹ bảng tính phí TBP và tick xác nhận trước khi cấp số GCN & số TBP chính thức."
      confirm-label="Xác nhận phí & Cấp số GCN/TBP"
      confirm-severity="success"
      :loading="feeReviewSaving"
      :editable="false"
      :ask-issue-date="true"
      :ask-reason="true"
      :fee-data="feeReviewData"
      @confirm="onFeeReviewApprove"
    />
  </div>
</template>
