<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const loading = ref(false)
const items = ref([])
const filters = reactive({ q: '', duyet: '' })

const dialogVisible = ref(false)
const isEditing = ref(false)
const saving = ref(false)
const form = reactive({ id: null, hang_san_xuat_vn: '', hang_san_xuat_en: '' })

async function loadData() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/manufacturers', { params: filters })
    items.value = data.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function openCreate() {
  isEditing.value = false
  Object.assign(form, { id: null, hang_san_xuat_vn: '', hang_san_xuat_en: '' })
  dialogVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  Object.assign(form, {
    id: row.id,
    hang_san_xuat_vn: row.hang_san_xuat_vn || '',
    hang_san_xuat_en: row.hang_san_xuat_en || '',
  })
  dialogVisible.value = true
}

async function saveItem() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/catalogs/manufacturers/${form.id}`, { ...form })
    } else {
      await http.post('/catalogs/manufacturers', { ...form })
    }
    dialogVisible.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu hãng sản xuất.', life: 3000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

function approveItem(row) {
  const next = row.duyet === 'Đã duyệt' ? 'Chưa duyệt' : 'Đã duyệt'
  confirm.require({
    message: `Chuyển trạng thái hãng "${row.hang_san_xuat_vn}" sang "${next}"?`,
    header: 'Phê duyệt Hãng sản xuất',
    icon: 'pi pi-check-circle',
    accept: async () => {
      try {
        await http.post(`/catalogs/manufacturers/${row.id}/approve`, { duyet: next })
        toast.add({ severity: 'success', summary: 'Thành công', detail: `Đã chuyển sang ${next}.`, life: 3000 })
        await loadData()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function deleteItem(row) {
  confirm.require({
    message: `Xóa hãng sản xuất "${row.hang_san_xuat_vn}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/manufacturers/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa hãng sản xuất.', life: 3000 })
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
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2">
        <InputText v-model="filters.q" placeholder="Tìm tên hãng sản xuất..." class="w-64" @keyup.enter="loadData" />
        <Select
          v-model="filters.duyet"
          :options="[
            { label: 'Tất cả duyệt', value: '' },
            { label: 'Chưa duyệt', value: 'Chưa duyệt' },
            { label: 'Đã duyệt', value: 'Đã duyệt' },
          ]"
          option-label="label"
          option-value="value"
          class="w-40"
          @change="loadData"
        />
        <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined size="small" @click="loadData" />
      </div>
      <Button v-permission="'catalog.manufacturer.create'" icon="pi pi-plus" label="Thêm Hãng sản xuất" size="small" @click="openCreate" />
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="25" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 70px" />
        <Column field="hang_san_xuat_vn" header="Hãng sản xuất (Tiếng Việt)" />
        <Column field="hang_san_xuat_en" header="Hãng sản xuất (Tiếng Anh)" />
        <Column header="Duyệt" style="width: 115px">
          <template #body="{ data }">
            <Tag :value="data.duyet" :severity="data.duyet === 'Đã duyệt' ? 'success' : 'warn'" />
          </template>
        </Column>
        <Column header="Thao tác" style="width: 145px">
          <template #body="{ data }">
            <div class="flex gap-1">
              <Button v-permission="'catalog.manufacturer.approve'" icon="pi pi-check" text rounded size="small" severity="success" title="Duyệt / Bỏ duyệt" @click="approveItem(data)" />
              <Button v-permission="'catalog.manufacturer.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEdit(data)" />
              <Button v-permission="'catalog.manufacturer.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteItem(data)" />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" modal :header="isEditing ? 'Sửa Hãng sản xuất' : 'Thêm Hãng sản xuất'" class="w-full max-w-lg mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên hãng sản xuất (Tiếng Việt) *</label>
          <InputText v-model="form.hang_san_xuat_vn" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên hãng sản xuất (Tiếng Anh)</label>
          <InputText v-model="form.hang_san_xuat_en" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dialogVisible = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="saving" @click="saveItem" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
