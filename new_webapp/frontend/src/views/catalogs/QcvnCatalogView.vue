<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Dialog from 'primevue/dialog'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const loading = ref(false)
const items = ref([])
const q = ref('')

const dialogVisible = ref(false)
const isEditing = ref(false)
const saving = ref(false)
const form = reactive({ id: null, qcvn: '', dongia: 0, dongia2: null, ghichu: '', ghichu36: '' })

function formatMoney(v) {
  if (v === null || v === undefined || v === '') return '—'
  return new Intl.NumberFormat('vi-VN').format(Number(v)) + ' đ'
}

async function loadQcvn() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/qcvn', { params: { q: q.value } })
    items.value = data.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function openCreate() {
  isEditing.value = false
  Object.assign(form, { id: null, qcvn: '', dongia: 0, dongia2: null, ghichu: '', ghichu36: '' })
  dialogVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  Object.assign(form, {
    id: row.id,
    qcvn: row.qcvn || '',
    dongia: Number(row.dongia || 0),
    dongia2: row.dongia2 !== null && row.dongia2 !== undefined ? Number(row.dongia2) : null,
    ghichu: row.ghichu || '',
    ghichu36: row.ghichu36 || '',
  })
  dialogVisible.value = true
}

async function saveQcvn() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/catalogs/qcvn/${form.id}`, { ...form })
    } else {
      await http.post('/catalogs/qcvn', { ...form })
    }
    dialogVisible.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu quy chuẩn kỹ thuật.', life: 3000 })
    await loadQcvn()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

function deleteQcvn(row) {
  confirm.require({
    message: `Xóa quy chuẩn kỹ thuật "${row.qcvn}" khỏi danh mục?`,
    header: 'Xác nhận xóa QCVN',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/qcvn/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa QCVN.', life: 3000 })
        await loadQcvn()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

onMounted(loadQcvn)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex items-center gap-2">
        <InputText v-model="q" placeholder="Tìm mã QCVN hoặc ghi chú..." class="w-72" @keyup.enter="loadQcvn" />
        <Button icon="pi pi-search" label="Tìm" severity="secondary" outlined size="small" @click="loadQcvn" />
      </div>
      <Button v-permission="'catalog.qcvn.create'" icon="pi pi-plus" label="Thêm QCVN" size="small" @click="openCreate" />
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="25" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 65px" />
        <Column field="qcvn" header="Quy chuẩn kỹ thuật" style="min-width: 210px">
          <template #body="{ data }">
            <span class="font-semibold text-slate-800">{{ data.qcvn }}</span>
          </template>
        </Column>
        <Column header="Đơn giá cũ (dongia)" style="width: 150px">
          <template #body="{ data }">{{ formatMoney(data.dongia) }}</template>
        </Column>
        <Column header="Đơn giá mới (dongia2)" style="width: 155px">
          <template #body="{ data }">
            <span class="font-semibold text-blue-700">{{ formatMoney(data.dongia2) }}</span>
          </template>
        </Column>
        <Column field="ghichu" header="Ghi chú (TT29)" style="min-width: 180px" />
        <Column field="ghichu36" header="Ghi chú (TT36 — từ 01/07/2026)" style="min-width: 180px" />
        <Column header="Thao tác" style="width: 110px">
          <template #body="{ data }">
            <div class="flex gap-1">
              <Button v-permission="'catalog.qcvn.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEdit(data)" />
              <Button v-permission="'catalog.qcvn.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteQcvn(data)" />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" modal :header="isEditing ? 'Sửa QCVN' : 'Thêm QCVN mới'" class="w-full max-w-xl mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Mã Quy chuẩn kỹ thuật *</label>
          <InputText v-model="form.qcvn" placeholder="VD: QCVN 54:2020/BTTTT" fluid />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Đơn giá cũ (dongia) *</label>
            <InputNumber v-model="form.dongia" :min="0" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Đơn giá mới (dongia2 — từ 30/07/2026)</label>
            <InputNumber v-model="form.dongia2" :min="0" fluid />
          </div>
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Ghi chú TT29 (ghichu)</label>
          <Textarea v-model="form.ghichu" rows="2" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Ghi chú TT36 (ghichu36)</label>
          <Textarea v-model="form.ghichu36" rows="2" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dialogVisible = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="saving" @click="saveQcvn" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
