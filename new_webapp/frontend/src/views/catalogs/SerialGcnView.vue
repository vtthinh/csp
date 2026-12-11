<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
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
const unassignedGcns = ref([])
const selectedRows = ref([])

const filters = reactive({
  status: 'unused',
  q: '',
  page: 1,
  per_page: 30,
})

const assignForm = reactive({
  serial_id: null,
  certificate_id: null,
})
const assigning = ref(false)

const genDialog = ref(false)
const generating = ref(false)
const genForm = reactive({
  prefix: 'TQC',
  start_number: 1,
  quantity: 100,
})

const unusedItemsOnPage = computed(() => items.value.filter((x) => !x.da_su_dung))
const deletableSelection = computed(() => selectedRows.value.filter((x) => !x.da_su_dung))

async function loadData() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/serials', { params: filters })
    items.value = data.items || []
    unassignedGcns.value = data.unassigned_gcns || []
    genForm.start_number = Number(data.next_start_number || 1)
    selectedRows.value = []

    if (unusedItemsOnPage.value.length > 0 && !assignForm.serial_id) {
      assignForm.serial_id = unusedItemsOnPage.value[0].id
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

async function submitGenerate() {
  generating.value = true
  try {
    const res = await http.post('/catalogs/serials/generate', { ...genForm })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3500 })
    genDialog.value = false
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    generating.value = false
  }
}

async function submitAssign() {
  if (!assignForm.serial_id || !assignForm.certificate_id) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Vui lòng chọn cả Serial phôi chưa dùng và Số GCN.', life: 3000 })
    return
  }
  assigning.value = true
  try {
    const res = await http.post('/catalogs/serials/assign', { ...assignForm })
    toast.add({ severity: 'success', summary: 'Đã gán phôi', detail: res.message, life: 3500 })
    assignForm.serial_id = null
    assignForm.certificate_id = null
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi gán phôi', detail: err.message, life: 4500 })
    await loadData()
  } finally {
    assigning.value = false
  }
}

function deleteSelected() {
  const ids = deletableSelection.value.map((x) => x.id)
  if (!ids.length) return
  confirm.require({
    message: `Xác nhận xóa ${ids.length} serial phôi chưa sử dụng đã chọn?`,
    header: 'Xác nhận xóa theo lô chọn',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        const res = await http.post('/catalogs/serials/delete-selected', { ids })
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: res.message, life: 3000 })
        await loadData()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function deleteSingle(row) {
  confirm.require({
    message: `Xóa serial phôi "${row.so_serial_phoi_gcn}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/serials/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa serial phôi.', life: 3000 })
        await loadData()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

onMounted(loadData)
</script>

<template>
  <div class="space-y-4">
    <!-- Gán phôi nguyên tử (WHERE da_su_dung = 0) -->
    <div v-permission="'catalog.serial.assign'" class="bg-white rounded-xl border border-slate-200 p-4 space-y-3">
      <div class="flex items-center justify-between">
        <div>
          <h2 class="text-sm font-bold text-slate-800">Gán Serial phôi cho GCN đã cấp (Giao dịch nguyên tử FOR UPDATE)</h2>
          <p class="text-xs text-slate-500">Hệ thống khóa dòng phôi chưa sử dụng và GCN để chống cấp trùng khi nhiều người thao tác đồng thời.</p>
        </div>
      </div>

      <div class="grid grid-cols-1 md:grid-cols-12 gap-3 items-end">
        <div class="md:col-span-4 flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Chọn Serial phôi chưa sử dụng</label>
          <Select
            v-model="assignForm.serial_id"
            :options="unusedItemsOnPage"
            option-label="so_serial_phoi_gcn"
            option-value="id"
            filter
            placeholder="Chọn serial phôi"
            fluid
          />
        </div>
        <div class="md:col-span-5 flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Chọn Số GCN chính thức chưa có phôi ({{ unassignedGcns.length }})</label>
          <Select
            v-model="assignForm.certificate_id"
            :options="unassignedGcns"
            :option-label="(g) => `${g.so_gcn} (${g.so_ho_so} — ${g.ngay_cap_gcn})`"
            option-value="certificate_id"
            filter
            placeholder="Chọn số GCN cần gán"
            fluid
          />
        </div>
        <div class="md:col-span-3">
          <Button icon="pi pi-link" label="Gán phôi cho GCN" class="w-full" :loading="assigning" @click="submitAssign" />
        </div>
      </div>
    </div>

    <!-- Toolbar danh sách kho phôi -->
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2">
        <InputText v-model="filters.q" placeholder="Tìm số serial hoặc số GCN..." class="w-60" @keyup.enter="filters.page = 1; loadData()" />
        <Select
          v-model="filters.status"
          :options="[
            { label: 'Chưa sử dụng', value: 'unused' },
            { label: 'Đã sử dụng', value: 'used' },
            { label: 'Tất cả', value: 'all' },
          ]"
          option-label="label"
          option-value="value"
          class="w-44"
          @change="filters.page = 1; loadData()"
        />
        <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined size="small" @click="filters.page = 1; loadData()" />
      </div>

      <div class="flex items-center gap-2">
        <Button
          v-permission="'catalog.serial.delete'"
          icon="pi pi-trash"
          :label="`Xóa đã chọn (${deletableSelection.length})`"
          severity="danger"
          outlined
          size="small"
          :disabled="!deletableSelection.length"
          @click="deleteSelected"
        />
        <Button v-permission="'catalog.serial.generate'" icon="pi pi-plus" label="Tạo dải Serial mới" size="small" @click="genDialog = true" />
      </div>
    </div>

    <!-- Table -->
    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable
        v-model:selection="selectedRows"
        :value="items"
        :loading="loading"
        data-key="id"
        striped-rows
        size="small"
        responsive-layout="scroll"
      >
        <Column selection-mode="multiple" style="width: 45px" />
        <Column field="id" header="ID" style="width: 75px" />
        <Column field="so_serial_phoi_gcn" header="Số Serial phôi GCN" style="min-width: 190px">
          <template #body="{ data }">
            <span class="font-mono font-semibold text-slate-800">{{ data.so_serial_phoi_gcn }}</span>
          </template>
        </Column>
        <Column header="Trạng thái" style="width: 140px">
          <template #body="{ data }">
            <Tag :value="data.da_su_dung ? 'Đã sử dụng' : 'Chưa dùng'" :severity="data.da_su_dung ? 'secondary' : 'success'" />
          </template>
        </Column>
        <Column header="Đã gán cho GCN" style="min-width: 200px">
          <template #body="{ data }">
            <span v-if="data.assigned_so_gcn" class="font-mono text-xs text-blue-700 font-semibold">
              {{ data.assigned_so_gcn }} ({{ data.assigned_ngay_cap }})
            </span>
            <span v-else class="text-xs text-slate-400">—</span>
          </template>
        </Column>
        <Column field="created" header="Ngày tạo" style="width: 170px" />
        <Column header="Thao tác" style="width: 90px">
          <template #body="{ data }">
            <Button
              v-if="!data.da_su_dung"
              v-permission="'catalog.serial.delete'"
              icon="pi pi-trash"
              text
              rounded
              size="small"
              severity="danger"
              title="Xóa phôi chưa dùng"
              @click="deleteSingle(data)"
            />
          </template>
        </Column>
      </DataTable>

      <div class="p-3 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
        <span>Trang {{ filters.page }} · Hiển thị {{ items.length }} phôi (đã bỏ nút xóa hàng loạt toàn kho phôi để đảm bảo an toàn dữ liệu)</span>
        <div class="flex gap-2">
          <Button icon="pi pi-chevron-left" label="Trước" size="small" severity="secondary" outlined :disabled="filters.page <= 1" @click="filters.page--; loadData()" />
          <Button icon="pi pi-chevron-right" icon-pos="right" label="Sau" size="small" severity="secondary" outlined :disabled="items.length < filters.per_page" @click="filters.page++; loadData()" />
        </div>
      </div>
    </div>

    <!-- Modal tạo dải Serial -->
    <Dialog v-model:visible="genDialog" modal header="Tạo dải Serial phôi GCN mới" class="w-full max-w-md mx-4">
      <div class="space-y-3 pt-1">
        <Message severity="info" :closable="false">
          Định dạng sinh tự động: <code>{Tiền tố}{7 chữ số}</code>. Số trùng sẽ tự động bỏ qua an toàn.
        </Message>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tiền tố (Prefix)</label>
          <InputText v-model="genForm.prefix" placeholder="VD: TQC hoặc để trống" fluid />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Số bắt đầu *</label>
            <InputNumber v-model="genForm.start_number" :min="1" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Số lượng (1..5000) *</label>
            <InputNumber v-model="genForm.quantity" :min="1" :max="5000" fluid />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="genDialog = false" />
          <Button label="Khởi tạo dải phôi" icon="pi pi-check" :loading="generating" @click="submitGenerate" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
