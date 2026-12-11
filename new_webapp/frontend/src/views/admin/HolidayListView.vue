<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Dialog from 'primevue/dialog'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const loading = ref(false)
const items = ref([])
const years = ref([])
const selectedYear = ref(0)

const dialogVisible = ref(false)
const isEditing = ref(false)
const saving = ref(false)
const form = reactive({ id: null, ngayletet: '', ghichu: '' })

async function loadHolidays() {
  loading.value = true
  try {
    const data = await http.get('/admin/holidays', {
      params: selectedYear.value ? { year: selectedYear.value } : {},
    })
    items.value = data.items || []
    years.value = [{ label: 'Tất cả các năm', value: 0 }, ...(data.years || []).map((y) => ({ label: `Năm ${y}`, value: y }))]
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function openCreate() {
  isEditing.value = false
  form.id = null
  form.ngayletet = ''
  form.ghichu = ''
  dialogVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  form.id = row.id
  form.ngayletet = row.ngayletet
  form.ghichu = row.ghichu
  dialogVisible.value = true
}

async function saveHoliday() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/admin/holidays/${form.id}`, { ngayletet: form.ngayletet, ghichu: form.ghichu })
      toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã cập nhật ngày lễ.', life: 3000 })
    } else {
      await http.post('/admin/holidays', { ngayletet: form.ngayletet, ghichu: form.ghichu })
      toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã thêm ngày nghỉ lễ.', life: 3000 })
    }
    dialogVisible.value = false
    await loadHolidays()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

function confirmDelete(row) {
  confirm.require({
    message: `Xóa ngày nghỉ lễ ${row.ngayletet} (${row.ghichu})?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/admin/holidays/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa ngày nghỉ lễ.', life: 3000 })
        await loadHolidays()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

async function seedFixedYear() {
  const targetYear = selectedYear.value || new Date().getFullYear()
  try {
    const res = await http.post('/admin/holidays/seed-year', { year: targetYear })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3500 })
    await loadHolidays()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  }
}

onMounted(loadHolidays)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex items-center gap-2">
        <Select v-model="selectedYear" :options="years" option-label="label" option-value="value" class="w-48" @change="loadHolidays" />
      </div>
      <div class="flex items-center gap-2">
        <Button
          v-permission="'system.holiday.manage'"
          icon="pi pi-calendar-plus"
          :label="`Khởi tạo 5 lễ cố định ${selectedYear || new Date().getFullYear()}`"
          severity="secondary"
          outlined
          @click="seedFixedYear"
        />
        <Button v-permission="'system.holiday.manage'" icon="pi pi-plus" label="Thêm ngày lễ" @click="openCreate" />
      </div>
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="25" striped-rows size="small">
        <Column field="id" header="ID" style="width: 70px" />
        <Column field="ngayletet" header="Ngày nghỉ lễ" style="width: 160px">
          <template #body="{ data }">
            <span class="font-mono font-semibold text-slate-800">{{ data.ngayletet }}</span>
          </template>
        </Column>
        <Column field="ghichu" header="Tên ngày lễ / Ghi chú" />
        <Column field="created" header="Ngày tạo" style="width: 180px" />
        <Column header="Thao tác" style="width: 120px">
          <template #body="{ data }">
            <div class="flex gap-1">
              <Button v-permission="'system.holiday.manage'" icon="pi pi-pencil" text rounded size="small" @click="openEdit(data)" />
              <Button v-permission="'system.holiday.manage'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="confirmDelete(data)" />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" modal :header="isEditing ? 'Sửa ngày nghỉ lễ' : 'Thêm ngày nghỉ lễ'" class="w-full max-w-md mx-4">
      <div class="space-y-4 pt-1">
        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Ngày nghỉ (YYYY-MM-DD) *</label>
          <InputText v-model="form.ngayletet" type="date" fluid />
        </div>
        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Ghi chú / Tên ngày lễ *</label>
          <InputText v-model="form.ghichu" placeholder="VD: Nghỉ Tết Nguyên đán" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dialogVisible = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="saving" @click="saveHoliday" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
