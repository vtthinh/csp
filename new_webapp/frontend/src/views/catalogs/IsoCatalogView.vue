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
const certTypes = ref([])
const filters = reactive({ q: '', duyet: '', expiry: '' })

const dialogVisible = ref(false)
const isEditing = ref(false)
const saving = ref(false)
const form = reactive({
  id: null,
  so_gcn_iso_pt1: '',
  ngay_cap_iso_pt1: '',
  ngay_het_han_iso_pt1: '',
  to_chuc_cap_iso_pt1: '',
  nha_may_san_xuat: '',
  dia_chi_noi_san_xuat: '',
  loai_chung_chi: '',
})

async function loadIso() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/iso-certificates', { params: filters })
    items.value = data.items || []
    certTypes.value = data.cert_types || []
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
    so_gcn_iso_pt1: '',
    ngay_cap_iso_pt1: '',
    ngay_het_han_iso_pt1: '',
    to_chuc_cap_iso_pt1: '',
    nha_may_san_xuat: '',
    dia_chi_noi_san_xuat: '',
    loai_chung_chi: '',
  })
  dialogVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  Object.assign(form, {
    id: row.id,
    so_gcn_iso_pt1: row.so_gcn_iso_pt1 || '',
    ngay_cap_iso_pt1: row.ngay_cap_iso_pt1 || '',
    ngay_het_han_iso_pt1: row.ngay_het_han_iso_pt1 || '',
    to_chuc_cap_iso_pt1: row.to_chuc_cap_iso_pt1 || '',
    nha_may_san_xuat: row.nha_may_san_xuat || '',
    dia_chi_noi_san_xuat: row.dia_chi_noi_san_xuat || '',
    loai_chung_chi: row.loai_chung_chi || '',
  })
  dialogVisible.value = true
}

async function saveIso() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/catalogs/iso-certificates/${form.id}`, { ...form })
    } else {
      await http.post('/catalogs/iso-certificates', { ...form })
    }
    dialogVisible.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu chứng chỉ ISO.', life: 3000 })
    await loadIso()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

function approveIso(row) {
  const next = row.duyet === 'Đã duyệt' ? 'Chưa duyệt' : 'Đã duyệt'
  confirm.require({
    message: `Chuyển trạng thái chứng chỉ "${row.so_gcn_iso_pt1}" sang "${next}"?`,
    header: 'Phê duyệt chứng chỉ ISO',
    icon: 'pi pi-check-circle',
    accept: async () => {
      try {
        await http.post(`/catalogs/iso-certificates/${row.id}/approve`, { duyet: next })
        toast.add({ severity: 'success', summary: 'Thành công', detail: `Đã chuyển sang ${next}.`, life: 3000 })
        await loadIso()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function deleteIso(row) {
  confirm.require({
    message: `Xóa chứng chỉ ISO "${row.so_gcn_iso_pt1}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/iso-certificates/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa chứng chỉ ISO.', life: 3000 })
        await loadIso()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

onMounted(loadIso)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2">
        <InputText v-model="filters.q" placeholder="Tìm số ISO, nhà máy, địa chỉ..." class="w-64" @keyup.enter="loadIso" />
        <Select
          v-model="filters.expiry"
          :options="[
            { label: 'Tất cả hiệu lực', value: '' },
            { label: 'Đã hết hạn (<= 0 ngày)', value: 'expired' },
            { label: 'Sắp hết hạn (< 50 ngày)', value: 'expiring_soon' },
            { label: 'Còn hạn (>= 50 ngày)', value: 'valid' },
          ]"
          option-label="label"
          option-value="value"
          class="w-52"
          @change="loadIso"
        />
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
          @change="loadIso"
        />
        <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined size="small" @click="loadIso" />
      </div>
      <Button v-permission="'catalog.iso.create'" icon="pi pi-plus" label="Thêm Chứng chỉ ISO" size="small" @click="openCreate" />
    </div>

    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="20" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 60px" />
        <Column header="Số chứng chỉ ISO & Loại" style="min-width: 190px">
          <template #body="{ data }">
            <div class="font-semibold text-slate-800">{{ data.so_gcn_iso_pt1 }}</div>
            <div class="text-xs text-slate-500">{{ data.loai_chung_chi || '—' }} · {{ data.to_chuc_cap_iso_pt1 || '—' }}</div>
          </template>
        </Column>
        <Column header="Hiệu lực & Cảnh báo" style="width: 190px">
          <template #body="{ data }">
            <div class="text-xs text-slate-600">{{ data.ngay_cap_iso_pt1 || '—' }} → {{ data.ngay_het_han_iso_pt1 || '—' }}</div>
            <div class="mt-1">
              <Tag v-if="data.expiry_status === 'expired'" :value="`Hết hạn (${data.so_ngay_con_lai} ngày)`" severity="danger" class="!text-[11px]" />
              <Tag v-else-if="data.expiry_status === 'expiring_soon'" :value="`Sắp hết hạn (${data.so_ngay_con_lai} ngày)`" severity="warn" class="!text-[11px]" />
              <Tag v-else-if="data.expiry_status === 'valid'" :value="`Còn ${data.so_ngay_con_lai} ngày`" severity="success" class="!text-[11px]" />
              <span v-else class="text-xs text-slate-400">Chưa có ngày hết hạn</span>
            </div>
          </template>
        </Column>
        <Column header="Nhà máy & Địa chỉ sản xuất" style="min-width: 240px">
          <template #body="{ data }">
            <div class="font-medium text-slate-800 text-sm">{{ data.nha_may_san_xuat }}</div>
            <div class="text-xs text-slate-500">{{ data.dia_chi_noi_san_xuat }}</div>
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
              <Button v-permission="'catalog.iso.approve'" icon="pi pi-check" text rounded size="small" severity="success" title="Duyệt / Bỏ duyệt" @click="approveIso(data)" />
              <Button v-permission="'catalog.iso.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEdit(data)" />
              <Button v-permission="'catalog.iso.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteIso(data)" />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" modal :header="isEditing ? 'Sửa Chứng chỉ ISO' : 'Thêm Chứng chỉ ISO'" class="w-full max-w-2xl mx-4">
      <div class="space-y-3 pt-1">
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Số GCN chứng chỉ ISO *</label>
            <InputText v-model="form.so_gcn_iso_pt1" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Loại chứng chỉ</label>
            <Select v-model="form.loai_chung_chi" :options="certTypes" editable placeholder="VD: ISO 9001:2015" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Ngày cấp ISO</label>
            <InputText v-model="form.ngay_cap_iso_pt1" type="date" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Ngày hết hạn ISO</label>
            <InputText v-model="form.ngay_het_han_iso_pt1" type="date" fluid />
          </div>
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tổ chức cấp ISO</label>
          <InputText v-model="form.to_chuc_cap_iso_pt1" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Nhà máy sản xuất *</label>
          <InputText v-model="form.nha_may_san_xuat" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Địa chỉ nơi sản xuất</label>
          <InputText v-model="form.dia_chi_noi_san_xuat" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dialogVisible = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="saving" @click="saveIso" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
