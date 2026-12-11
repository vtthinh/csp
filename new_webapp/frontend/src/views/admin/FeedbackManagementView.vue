<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const loading = ref(false)
const items = ref([])
const total = ref(0)
const summary = reactive({ total: 0, new_count: 0, in_progress_count: 0, resolved_count: 0 })

const filters = reactive({
  status: '',
  report_type: '',
  severity: '',
  reporter_type: '',
  q: '',
  page: 1,
  per_page: 25,
})

const statusOptions = [
  { label: 'Tất cả trạng thái', value: '' },
  { label: 'Mới tiếp nhận', value: 'NEW' },
  { label: 'Đang xử lý', value: 'IN_PROGRESS' },
  { label: 'Đã khắc phục', value: 'RESOLVED' },
  { label: 'Đã đóng', value: 'CLOSED' },
]

const handleStatusOptions = statusOptions.filter((o) => o.value !== '')

const typeOptions = [
  { label: 'Tất cả loại', value: '' },
  { label: 'Báo lỗi', value: 'ERROR' },
  { label: 'Góp ý', value: 'FEEDBACK' },
  { label: 'Cải tiến', value: 'IMPROVEMENT' },
]

const severityOptions = [
  { label: 'Tất cả mức độ', value: '' },
  { label: 'Khẩn cấp', value: 'CRITICAL' },
  { label: 'Cao', value: 'HIGH' },
  { label: 'Trung bình', value: 'MEDIUM' },
  { label: 'Thấp', value: 'LOW' },
]

const sourceOptions = [
  { label: 'Tất cả nguồn gửi', value: '' },
  { label: 'Cán bộ nội bộ', value: 'STAFF' },
  { label: 'Doanh nghiệp (Cổng Online)', value: 'PORTAL' },
]

const detailDialog = ref(false)
const selectedItem = ref(null)
const saving = ref(false)
const handleForm = reactive({ status: 'IN_PROGRESS', admin_note: '' })

function statusMeta(st) {
  switch (st) {
    case 'IN_PROGRESS':
      return { label: 'Đang xử lý', severity: 'warn' }
    case 'RESOLVED':
      return { label: 'Đã khắc phục', severity: 'success' }
    case 'CLOSED':
      return { label: 'Đã đóng', severity: 'secondary' }
    default:
      return { label: 'Mới tiếp nhận', severity: 'info' }
  }
}

function typeMeta(t) {
  switch (t) {
    case 'FEEDBACK':
      return { label: 'Góp ý', severity: 'info' }
    case 'IMPROVEMENT':
      return { label: 'Cải tiến', severity: 'success' }
    default:
      return { label: 'Báo lỗi', severity: 'danger' }
  }
}

function severityMeta(sev) {
  switch (sev) {
    case 'CRITICAL':
      return { label: 'Khẩn cấp', severity: 'danger' }
    case 'HIGH':
      return { label: 'Cao', severity: 'warn' }
    case 'LOW':
      return { label: 'Thấp', severity: 'secondary' }
    default:
      return { label: 'Trung bình', severity: 'info' }
  }
}

async function loadList() {
  loading.value = true
  try {
    const { data, meta } = await http.get('/admin/feedbacks', {
      params: filters,
      withMeta: true,
    })
    items.value = data?.items || []
    Object.assign(summary, data?.summary || { total: 0, new_count: 0, in_progress_count: 0, resolved_count: 0 })
    total.value = meta?.total ?? items.value.length
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được danh sách', detail: err?.message || '', life: 4000 })
  } finally {
    loading.value = false
  }
}

function searchNow() {
  filters.page = 1
  loadList()
}

function resetFilters() {
  filters.status = ''
  filters.report_type = ''
  filters.severity = ''
  filters.reporter_type = ''
  filters.q = ''
  filters.page = 1
  loadList()
}

function openDetail(row) {
  selectedItem.value = row
  handleForm.status = row.status === 'NEW' ? 'IN_PROGRESS' : row.status
  handleForm.admin_note = row.admin_note || ''
  detailDialog.value = true
}

async function saveHandling() {
  if (!selectedItem.value) return
  saving.value = true
  try {
    const res = await http.patch(`/admin/feedbacks/${selectedItem.value.id}`, {
      status: handleForm.status,
      admin_note: handleForm.admin_note,
    })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res?.message || 'Đã cập nhật.', life: 3500 })
    detailDialog.value = false
    await loadList()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err?.message || '', life: 4500 })
  } finally {
    saving.value = false
  }
}

function confirmDelete(row) {
  confirm.require({
    message: `Xóa phản hồi "${row.report_code} — ${row.title}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-exclamation-triangle',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Xóa',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.delete(`/admin/feedbacks/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: res?.message || '', life: 3000 })
        await loadList()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Không xóa được', detail: err?.message || '', life: 4000 })
      }
    },
  })
}

onMounted(loadList)
</script>

<template>
  <div class="space-y-4 w-full">
    <!-- Summary cards -->
    <div class="grid grid-cols-2 lg:grid-cols-4 gap-3">
      <div class="bg-white rounded-xl border border-slate-200 p-3.5">
        <div class="text-xs text-slate-500">Tổng tiếp nhận</div>
        <div class="text-xl font-bold text-slate-800 mt-0.5">{{ summary.total }}</div>
      </div>
      <div
        class="bg-white rounded-xl border border-sky-200 p-3.5 cursor-pointer hover:bg-sky-50/40"
        @click="filters.status = 'NEW'; searchNow()"
      >
        <div class="text-xs text-sky-700">Mới tiếp nhận (chờ xem)</div>
        <div class="text-xl font-bold text-sky-700 mt-0.5">{{ summary.new_count }}</div>
      </div>
      <div
        class="bg-white rounded-xl border border-amber-200 p-3.5 cursor-pointer hover:bg-amber-50/40"
        @click="filters.status = 'IN_PROGRESS'; searchNow()"
      >
        <div class="text-xs text-amber-700">Đang xử lý</div>
        <div class="text-xl font-bold text-amber-700 mt-0.5">{{ summary.in_progress_count }}</div>
      </div>
      <div
        class="bg-white rounded-xl border border-emerald-200 p-3.5 cursor-pointer hover:bg-emerald-50/40"
        @click="filters.status = 'RESOLVED'; searchNow()"
      >
        <div class="text-xs text-emerald-700">Đã khắc phục / Đóng</div>
        <div class="text-xl font-bold text-emerald-700 mt-0.5">{{ summary.resolved_count }}</div>
      </div>
    </div>

    <!-- Filters -->
    <div class="bg-white rounded-xl border border-slate-200 p-3.5 flex flex-wrap items-center gap-2.5">
      <InputText
        v-model="filters.q"
        placeholder="Tìm theo mã, tiêu đề, người gửi, URL..."
        class="flex-1 min-w-[220px]"
        @keyup.enter="searchNow"
      />
      <Select v-model="filters.status" :options="statusOptions" option-label="label" option-value="value" class="w-44" @change="searchNow" />
      <Select v-model="filters.report_type" :options="typeOptions" option-label="label" option-value="value" class="w-36" @change="searchNow" />
      <Select v-model="filters.severity" :options="severityOptions" option-label="label" option-value="value" class="w-40" @change="searchNow" />
      <Select v-model="filters.reporter_type" :options="sourceOptions" option-label="label" option-value="value" class="w-48" @change="searchNow" />
      <Button icon="pi pi-search" label="Lọc" size="small" @click="searchNow" />
      <Button icon="pi pi-refresh" severity="secondary" outlined size="small" title="Xóa bộ lọc" @click="resetFilters" />
    </div>

    <!-- Table -->
    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" stripedRows responsiveLayout="scroll">
        <Column header="Mã / Thời gian" style="width: 150px">
          <template #body="{ data }">
            <div class="font-mono font-semibold text-sky-700">{{ data.report_code }}</div>
            <div class="text-xs text-slate-500">{{ data.created_at }}</div>
          </template>
        </Column>

        <Column header="Người gửi" style="min-width: 190px">
          <template #body="{ data }">
            <div class="font-medium text-slate-800">{{ data.reporter_name }}</div>
            <div class="flex items-center gap-1.5 mt-0.5">
              <Tag
                :value="data.reporter_type === 'PORTAL' ? 'Doanh nghiệp' : 'Cán bộ'"
                :severity="data.reporter_type === 'PORTAL' ? 'warn' : 'secondary'"
              />
              <span v-if="data.reporter_region" class="text-xs text-slate-500">Miền {{ data.reporter_region }}</span>
            </div>
          </template>
        </Column>

        <Column header="Loại & Mức độ" style="width: 145px">
          <template #body="{ data }">
            <div class="flex flex-col items-start gap-1">
              <Tag :value="typeMeta(data.report_type).label" :severity="typeMeta(data.report_type).severity" />
              <Tag :value="severityMeta(data.severity).label" :severity="severityMeta(data.severity).severity" />
            </div>
          </template>
        </Column>

        <Column header="Nội dung phản ánh" style="min-width: 280px">
          <template #body="{ data }">
            <button type="button" class="text-left font-medium text-slate-800 hover:text-sky-700 hover:underline cursor-pointer" @click="openDetail(data)">
              {{ data.title }}
            </button>
            <div class="text-xs text-slate-500 mt-0.5 line-clamp-2">{{ data.description }}</div>
            <div v-if="data.page_url" class="text-xs font-mono text-slate-400 mt-0.5 truncate max-w-[360px]">
              {{ data.page_url }}
            </div>
          </template>
        </Column>

        <Column header="Trạng thái & Phản hồi" style="min-width: 190px">
          <template #body="{ data }">
            <Tag :value="statusMeta(data.status).label" :severity="statusMeta(data.status).severity" />
            <div v-if="data.admin_note" class="text-xs text-emerald-700 mt-1 line-clamp-2">
              {{ data.admin_note }}
            </div>
            <div v-if="data.handled_by_name" class="text-xs text-slate-400 mt-0.5">
              {{ data.handled_by_name }}
            </div>
          </template>
        </Column>

        <Column header="Thao tác" style="width: 110px">
          <template #body="{ data }">
            <div class="flex items-center gap-1">
              <Button icon="pi pi-eye" text rounded size="small" severity="info" title="Xem chi tiết & Xử lý" @click="openDetail(data)" />
              <Button icon="pi pi-trash" text rounded size="small" severity="danger" title="Xóa" @click="confirmDelete(data)" />
            </div>
          </template>
        </Column>

        <template #empty>
          <div class="text-center py-6 text-slate-400">Chưa có góp ý hoặc báo lỗi nào phù hợp bộ lọc.</div>
        </template>
      </DataTable>

      <div class="p-3 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
        <span>Tổng: {{ total }} phản hồi · Trang {{ filters.page }}</span>
        <div class="flex gap-2">
          <Button icon="pi pi-chevron-left" label="Trước" size="small" severity="secondary" outlined :disabled="filters.page <= 1" @click="filters.page--; loadList()" />
          <Button icon="pi pi-chevron-right" icon-pos="right" label="Sau" size="small" severity="secondary" outlined :disabled="items.length < filters.per_page" @click="filters.page++; loadList()" />
        </div>
      </div>
    </div>

    <!-- Detail & Handling Dialog -->
    <Dialog v-model:visible="detailDialog" modal header="Chi tiết & Xử lý Góp ý / Báo lỗi" class="w-full max-w-3xl mx-4">
      <div v-if="selectedItem" class="space-y-3 text-[13px]">
        <div class="flex flex-wrap items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded-lg p-3">
          <div class="space-y-0.5">
            <div class="flex items-center gap-2">
              <span class="font-mono font-bold text-sky-700">{{ selectedItem.report_code }}</span>
              <Tag :value="typeMeta(selectedItem.report_type).label" :severity="typeMeta(selectedItem.report_type).severity" />
              <Tag :value="severityMeta(selectedItem.severity).label" :severity="severityMeta(selectedItem.severity).severity" />
            </div>
            <div class="text-xs text-slate-600">
              Người gửi: <strong>{{ selectedItem.reporter_name }}</strong>
              <span v-if="selectedItem.reporter_email"> ({{ selectedItem.reporter_email }})</span>
              · Lúc {{ selectedItem.created_at }}
            </div>
          </div>
          <Tag :value="statusMeta(selectedItem.status).label" :severity="statusMeta(selectedItem.status).severity" />
        </div>

        <div class="space-y-1">
          <div class="font-semibold text-slate-900">{{ selectedItem.title }}</div>
          <div class="p-3 rounded-lg border border-slate-200 bg-white whitespace-pre-line text-slate-700">
            {{ selectedItem.description }}
          </div>
        </div>

        <div v-if="selectedItem.page_url || selectedItem.error_detail" class="rounded-lg border border-rose-200 bg-rose-50/50 p-3 space-y-1">
          <div class="text-xs font-semibold text-rose-800">Thông tin kỹ thuật kèm theo:</div>
          <div v-if="selectedItem.page_url" class="text-xs text-slate-700">
            Trang: <span class="font-mono">{{ selectedItem.page_url }}</span>
            <span v-if="selectedItem.page_title"> ({{ selectedItem.page_title }})</span>
          </div>
          <div v-if="selectedItem.error_detail" class="text-xs font-mono text-rose-800 whitespace-pre-wrap break-all">
            {{ selectedItem.error_detail }}
          </div>
          <div v-if="selectedItem.browser_info" class="text-xs text-slate-500 break-all">
            Trình duyệt: {{ selectedItem.browser_info }}
          </div>
        </div>

        <div v-if="selectedItem.has_screenshot" class="space-y-1">
          <div class="text-xs font-semibold text-slate-700">Ảnh chụp màn hình đính kèm:</div>
          <a :href="`/api/v1/feedbacks/${selectedItem.id}/screenshot`" target="_blank" rel="noopener">
            <img
              :src="`/api/v1/feedbacks/${selectedItem.id}/screenshot`"
              alt="Ảnh chụp màn hình báo lỗi"
              class="max-h-72 rounded-lg border border-slate-300 object-contain bg-slate-50 cursor-zoom-in"
            />
          </a>
        </div>

        <div class="border-t border-slate-200 pt-3 space-y-3">
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label class="block text-slate-700 font-medium mb-1">Cập nhật trạng thái</label>
              <Select v-model="handleForm.status" :options="handleStatusOptions" option-label="label" option-value="value" fluid />
            </div>
            <div class="sm:col-span-2">
              <label class="block text-slate-700 font-medium mb-1">Phản hồi / Ghi chú xử lý của Admin (hiển thị cho người gửi)</label>
              <Textarea v-model="handleForm.admin_note" rows="3" fluid placeholder="VD: Đã sửa xong ở bản cập nhật lúc..., bạn F5 để dùng lại nhé." />
            </div>
          </div>

          <Message v-if="selectedItem.reporter_type === 'STAFF'" severity="info" :closable="false">
            Khi lưu cập nhật, hệ thống tự động gửi thông báo chuông báo kết quả xử lý lại cho cán bộ đã gửi.
          </Message>
        </div>

        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Đóng" severity="secondary" text size="small" @click="detailDialog = false" />
          <Button label="Lưu kết quả xử lý" icon="pi pi-check" size="small" :loading="saving" @click="saveHandling" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
