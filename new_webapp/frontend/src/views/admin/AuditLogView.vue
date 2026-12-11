<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import InputText from 'primevue/inputtext'
import SelectButton from 'primevue/selectbutton'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const toast = useToast()
const loading = ref(false)
const items = ref([])
const total = ref(0)

const sourceOptions = [
  { label: 'Nhật ký tác động hệ thống', value: 'system' },
  { label: 'Lịch sử luân chuyển trạng thái hồ sơ', value: 'workflow' },
]

const filters = reactive({
  source: 'system',
  q: '',
  from: '',
  to: '',
  page: 1,
  per_page: 30,
})

async function loadLogs() {
  loading.value = true
  try {
    const res = await http.get('/admin/audit-logs', { params: filters })
    items.value = res.items || []
    // meta được xử lý ở response; với fetch helper hiện tại data là object
    total.value = items.value.length
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function onSourceChange() {
  filters.page = 1
  loadLogs()
}

onMounted(loadLogs)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <SelectButton v-model="filters.source" :options="sourceOptions" option-label="label" option-value="value" @change="onSourceChange" />

      <div class="flex flex-wrap items-center gap-2">
        <InputText v-model="filters.q" placeholder="Tìm email, hành động, bảng, số hồ sơ..." class="w-64" @keyup.enter="loadLogs" />
        <InputText v-model="filters.from" type="date" class="w-40" />
        <InputText v-model="filters.to" type="date" class="w-40" />
        <Button icon="pi pi-search" label="Tìm" @click="loadLogs" />
      </div>
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable v-if="filters.source === 'system'" :value="items" :loading="loading" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 75px" />
        <Column field="emaillogin" header="Tài khoản" style="width: 210px" />
        <Column field="action" header="Hành động" />
        <Column field="bang" header="Bảng tác động" style="width: 160px">
          <template #body="{ data }">
            <Tag :value="data.bang" severity="secondary" class="!text-[11px]" />
          </template>
        </Column>
        <Column field="biosserial" header="Thiết bị / IP" style="width: 150px" />
        <Column field="created" header="Thời điểm tạo" style="width: 170px" />
        <Column field="updated" header="Cập nhật" style="width: 170px" />
      </DataTable>

      <DataTable v-else :value="items" :loading="loading" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 75px" />
        <Column field="so_ho_so" header="Số hồ sơ" style="width: 150px" />
        <Column field="action" header="Hành động" style="width: 160px">
          <template #body="{ data }">
            <Tag :value="data.action" severity="info" class="!text-[11px]" />
          </template>
        </Column>
        <Column header="Chuyển trạng thái" style="min-width: 240px">
          <template #body="{ data }">
            <span class="text-xs text-slate-500">{{ data.from_status || '—' }}</span>
            <i class="pi pi-arrow-right mx-2 text-[10px] text-slate-400" />
            <span class="text-xs font-semibold text-slate-800">{{ data.to_status }}</span>
          </template>
        </Column>
        <Column field="actor_name" header="Người thực hiện" style="width: 170px" />
        <Column field="reason" header="Lý do / Ghi chú" />
        <Column field="created_at" header="Thời điểm" style="width: 170px" />
      </DataTable>

      <div class="p-3 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
        <span>Trang {{ filters.page }} · Hiển thị {{ items.length }} bản ghi</span>
        <div class="flex gap-2">
          <Button icon="pi pi-chevron-left" label="Trước" size="small" severity="secondary" outlined :disabled="filters.page <= 1" @click="filters.page--; loadLogs()" />
          <Button icon="pi pi-chevron-right" icon-pos="right" label="Sau" size="small" severity="secondary" outlined :disabled="items.length < filters.per_page" @click="filters.page++; loadLogs()" />
        </div>
      </div>
    </div>
  </div>
</template>
