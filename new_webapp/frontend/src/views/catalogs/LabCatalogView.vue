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
const form = reactive({
  id: null,
  ten_don_vi_do_kiem_vn: '',
  ten_don_vi_do_kiem_en: '',
  dia_chi: '',
  qdcd: '',
  thoihan: '',
  nguoi_lien_he: '',
  dien_thoai: '',
  email: '',
})

async function loadData() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/labs', { params: filters })
    items.value = data.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function openCreate() {
  isEditing.value = false
  Object.assign(form, {
    id: null,
    ten_don_vi_do_kiem_vn: '',
    ten_don_vi_do_kiem_en: '',
    dia_chi: '',
    qdcd: '',
    thoihan: '',
    nguoi_lien_he: '',
    dien_thoai: '',
    email: '',
  })
  dialogVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  Object.assign(form, {
    id: row.id,
    ten_don_vi_do_kiem_vn: row.ten_don_vi_do_kiem_vn || '',
    ten_don_vi_do_kiem_en: row.ten_don_vi_do_kiem_en || '',
    dia_chi: row.dia_chi || '',
    qdcd: row.qdcd || '',
    thoihan: row.thoihan || '',
    nguoi_lien_he: row.nguoi_lien_he || '',
    dien_thoai: row.dien_thoai || '',
    email: row.email || '',
  })
  dialogVisible.value = true
}

async function saveItem() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/catalogs/labs/${form.id}`, { ...form })
    } else {
      await http.post('/catalogs/labs', { ...form })
    }
    dialogVisible.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu đơn vị đo kiểm.', life: 3000 })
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
    message: `Chuyển trạng thái ĐVĐK "${row.ten_don_vi_do_kiem_vn}" sang "${next}"?`,
    header: 'Phê duyệt Đơn vị đo kiểm',
    icon: 'pi pi-check-circle',
    accept: async () => {
      try {
        await http.post(`/catalogs/labs/${row.id}/approve`, { duyet: next })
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
    message: `Xóa đơn vị đo kiểm "${row.ten_don_vi_do_kiem_vn}" khỏi cơ sở dữ liệu?`,
    header: 'Xác nhận xóa Đơn vị đo kiểm',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/labs/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa đơn vị đo kiểm.', life: 3000 })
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
        <InputText v-model="filters.q" placeholder="Tìm tên ĐVĐK, QĐ chỉ định, email..." class="w-64" @keyup.enter="loadData" />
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
      <Button v-permission="'catalog.lab.create'" icon="pi pi-plus" label="Thêm Đơn vị đo kiểm" size="small" @click="openCreate" />
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="20" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 60px" />
        <Column header="Đơn vị đo kiểm" style="min-width: 240px">
          <template #body="{ data }">
            <div class="font-semibold text-slate-800">{{ data.ten_don_vi_do_kiem_vn }}</div>
            <div v-if="data.ten_don_vi_do_kiem_en" class="text-xs text-slate-500 italic">{{ data.ten_don_vi_do_kiem_en }}</div>
            <div v-if="data.dia_chi" class="text-xs text-slate-500 mt-0.5">{{ data.dia_chi }}</div>
          </template>
        </Column>
        <Column header="QĐ chỉ định / Thời hạn" style="min-width: 170px">
          <template #body="{ data }">
            <div class="text-xs font-medium text-slate-700">{{ data.qdcd || '—' }}</div>
            <div class="text-xs text-slate-500">{{ data.thoihan || '—' }}</div>
          </template>
        </Column>
        <Column header="Liên hệ" style="min-width: 180px">
          <template #body="{ data }">
            <div class="text-xs text-slate-700">{{ data.nguoi_lien_he || '—' }}</div>
            <div class="text-xs text-slate-500">{{ data.dien_thoai || '—' }} · {{ data.email || '—' }}</div>
          </template>
        </Column>
        <Column header="Duyệt" style="width: 110px">
          <template #body="{ data }">
            <Tag :value="data.duyet" :severity="data.duyet === 'Đã duyệt' ? 'success' : 'warn'" />
          </template>
        </Column>
        <Column header="Thao tác" style="width: 140px">
          <template #body="{ data }">
            <div class="flex gap-1">
              <Button v-permission="'catalog.lab.approve'" icon="pi pi-check" text rounded size="small" severity="success" title="Duyệt / Bỏ duyệt" @click="approveItem(data)" />
              <Button v-permission="'catalog.lab.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEdit(data)" />
              <Button v-permission="'catalog.lab.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteItem(data)" />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" modal :header="isEditing ? 'Sửa Đơn vị đo kiểm' : 'Thêm Đơn vị đo kiểm'" class="w-full max-w-2xl mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên đơn vị đo kiểm (Tiếng Việt) *</label>
          <InputText v-model="form.ten_don_vi_do_kiem_vn" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên đơn vị đo kiểm (Tiếng Anh)</label>
          <InputText v-model="form.ten_don_vi_do_kiem_en" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Địa chỉ</label>
          <InputText v-model="form.dia_chi" fluid />
        </div>
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Quyết định chỉ định (qdcd)</label>
            <InputText v-model="form.qdcd" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Thời hạn hiệu lực (thoihan)</label>
            <InputText v-model="form.thoihan" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Người liên hệ</label>
            <InputText v-model="form.nguoi_lien_he" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Điện thoại</label>
            <InputText v-model="form.dien_thoai" fluid />
          </div>
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Email</label>
          <InputText v-model="form.email" type="email" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dialogVisible = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="saving" @click="saveItem" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
