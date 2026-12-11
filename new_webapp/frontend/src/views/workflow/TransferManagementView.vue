<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const router = useRouter()
const toast = useToast()

const loading = ref(false)
const items = ref([])
const history = ref([])

const dialogVisible = ref(false)
const dialogSaving = ref(false)
const dialogMode = ref('request') // request | approve | reject | direct
const targetRow = ref(null)
const form = reactive({ target_ma_i: 'A', reason: '' })

const regionOptions = [
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
]

async function loadData() {
  loading.value = true
  try {
    const data = await http.get('/workflow/transfers')
    items.value = data.items || []
    history.value = data.history || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tải danh sách luân chuyển', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

function openModal(row, mode) {
  targetRow.value = row
  dialogMode.value = mode
  form.target_ma_i = row.target_ma_i || (row.ma_i === 'A' ? 'B' : 'A')
  form.reason = ''
  dialogVisible.value = true
}

async function submitAction() {
  if (!targetRow.value) return
  if ((dialogMode.value === 'request' || dialogMode.value === 'reject') && !form.reason.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu lý do', detail: 'Vui lòng nhập lý do thực hiện.', life: 3500 })
    return
  }

  dialogSaving.value = true
  try {
    const did = targetRow.value.id
    let res
    if (dialogMode.value === 'request') {
      res = await http.post(`/dossiers/${did}/transfer/request`, {
        target_ma_i: form.target_ma_i,
        reason: form.reason,
      })
    } else {
      res = await http.post(`/dossiers/${did}/transfer/decision`, {
        decision: dialogMode.value,
        target_ma_i: form.target_ma_i,
        reason: form.reason,
      })
    }
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4000 })
    dialogVisible.value = false
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 4500 })
  } finally {
    dialogSaving.value = false
  }
}

function isWaitingTransfer(row) {
  return String(row.trang_thai_summary || '').includes('Chờ luân chuyển')
}

onMounted(() => loadData())
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Luân chuyển hồ sơ giữa các miền</h1>
        <p class="text-slate-500 mt-0.5">
          Điều phối hồ sơ trạng thái "Chờ phân công" / "Chờ luân chuyển" giữa Miền Bắc (A), Miền Nam (B) và Miền Trung (C).
        </p>
      </div>
      <Button
        icon="pi pi-refresh"
        label="Tải lại"
        severity="secondary"
        outlined
        size="small"
        :loading="loading"
        @click="loadData"
      />
    </div>

    <!-- Bảng hồ sơ luân chuyển -->
    <div class="bg-white border border-slate-200 rounded-lg p-3 space-y-2">
      <h3 class="text-slate-800">Hồ sơ chờ luân chuyển & chờ phân công ({{ items.length }})</h3>
      <DataTable :value="items" :loading="loading" paginator :rows="15" striped-rows size="small" responsive-layout="scroll">
        <template #empty>
          <div class="text-center py-6 text-slate-500">Không có hồ sơ nào đang chờ luân chuyển hoặc chờ phân công.</div>
        </template>
        <Column header="Số hồ sơ" style="min-width: 150px">
          <template #body="{ data }">
            <button
              type="button"
              class="text-sky-700 hover:underline text-left cursor-pointer"
              @click="router.push({ name: 'dossier-detail', params: { id: data.id } })"
            >
              {{ data.so_ho_so }}
            </button>
            <div class="text-slate-500">Ngày ĐK: {{ data.ngay_dang_ky || '-' }}</div>
          </template>
        </Column>
        <Column header="Miền hiện tại" style="width: 115px">
          <template #body="{ data }">
            <Tag :value="`Miền ${data.ma_i}`" severity="secondary" />
          </template>
        </Column>
        <Column header="Doanh nghiệp" style="min-width: 220px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-2">{{ data.don_vi_de_nghi_cnhq_vn }}</div>
            <div class="text-slate-500">{{ data.product_count }} sản phẩm</div>
          </template>
        </Column>
        <Column header="Trạng thái & Đề xuất" style="min-width: 210px">
          <template #body="{ data }">
            <Tag
              :value="data.trang_thai_summary"
              :severity="isWaitingTransfer(data) ? 'warn' : 'info'"
            />
            <div v-if="isWaitingTransfer(data) && data.target_ma_i" class="text-amber-700 mt-0.5">
              Đề xuất sang Miền {{ data.target_ma_i }} ({{ data.requested_by || '-' }})
            </div>
            <div v-if="isWaitingTransfer(data) && data.last_transfer_reason" class="text-slate-500 line-clamp-1">
              {{ data.last_transfer_reason }}
            </div>
          </template>
        </Column>
        <Column header="Thao tác" style="min-width: 230px">
          <template #body="{ data }">
            <div class="flex flex-wrap items-center gap-1">
              <Button
                v-if="!isWaitingTransfer(data)"
                v-permission="'transfer.request'"
                label="Đề nghị luân chuyển"
                icon="pi pi-send"
                severity="secondary"
                outlined
                size="small"
                @click="openModal(data, 'request')"
              />
              <Button
                v-if="!isWaitingTransfer(data)"
                v-permission="'transfer.approve'"
                label="Chuyển trực tiếp"
                icon="pi pi-arrows-h"
                size="small"
                @click="openModal(data, 'direct')"
              />
              <Button
                v-if="isWaitingTransfer(data)"
                v-permission="'transfer.approve'"
                label="Duyệt chuyển"
                icon="pi pi-check"
                severity="success"
                size="small"
                @click="openModal(data, 'approve')"
              />
              <Button
                v-if="isWaitingTransfer(data)"
                v-permission="'transfer.approve'"
                label="Từ chối"
                icon="pi pi-times"
                severity="danger"
                outlined
                size="small"
                @click="openModal(data, 'reject')"
              />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <!-- Lịch sử luân chuyển gần đây -->
    <div class="bg-white border border-slate-200 rounded-lg p-3 space-y-2">
      <h3 class="text-slate-800">Lịch sử luân chuyển gần đây</h3>
      <DataTable :value="history" paginator :rows="10" striped-rows size="small" responsive-layout="scroll">
        <template #empty>
          <div class="text-center py-4 text-slate-500">Chưa có lịch sử luân chuyển nào.</div>
        </template>
        <Column header="Thời gian" field="created_at" style="width: 165px" />
        <Column header="Số hồ sơ" field="so_ho_so" style="width: 140px" />
        <Column header="Hành động" field="action" style="width: 155px" />
        <Column header="Người thực hiện" field="actor_name" style="width: 155px" />
        <Column header="Nội dung / Lý do" field="reason" />
      </DataTable>
    </div>

    <!-- Modal Luân chuyển -->
    <Dialog
      v-model:visible="dialogVisible"
      :header="
        dialogMode === 'request'
          ? 'Đề nghị luân chuyển miền'
          : dialogMode === 'direct'
            ? 'Luân chuyển trực tiếp giữa các miền'
            : dialogMode === 'approve'
              ? 'Phê duyệt luân chuyển miền'
              : 'Từ chối đề nghị luân chuyển'
      "
      modal
      :style="{ width: '470px' }"
    >
      <div v-if="targetRow" class="space-y-3">
        <div class="text-slate-700">
          Hồ sơ {{ targetRow.so_ho_so }} (hiện tại: Miền {{ targetRow.ma_i }})
        </div>
        <div v-if="dialogMode !== 'reject'" class="space-y-1">
          <label class="block text-slate-600">Miền đích *</label>
          <Select v-model="form.target_ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">
            Lý do / Ghi chú {{ dialogMode === 'request' || dialogMode === 'reject' ? '*' : '(tùy chọn)' }}
          </label>
          <Textarea v-model="form.reason" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Hủy" severity="secondary" text size="small" @click="dialogVisible = false" />
        <Button
          label="Xác nhận"
          :severity="dialogMode === 'reject' ? 'danger' : 'primary'"
          size="small"
          :loading="dialogSaving"
          @click="submitAction"
        />
      </template>
    </Dialog>
  </div>
</template>
