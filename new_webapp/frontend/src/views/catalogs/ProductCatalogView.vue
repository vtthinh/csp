<script setup>
import { onMounted, reactive, ref } from 'vue'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const loading = ref(false)
const items = ref([])
const groups = ref([])
const qcvnOptions = ref([])
const filters = reactive({ q: '', duyet: '' })

const prodDialog = ref(false)
const prodEditing = ref(false)
const prodSaving = ref(false)
const prodForm = reactive({ id: null, ten_san_pham_vn: '', ten_san_pham_en: '', ma_s: 'A', qcvn: [] })

const grpDialog = ref(false)
const grpEditing = ref(false)
const grpSaving = ref(false)
const grpForm = reactive({ id: null, nhom_sp: '', ten_sp: '', ma_nhom: '', ma_sp: '', ghi_chu: '' })

async function loadData() {
  loading.value = true
  try {
    const data = await http.get('/catalogs/products', { params: filters })
    items.value = data.items || []
    groups.value = data.groups || []
    qcvnOptions.value = data.qcvn_options || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function splitQcvn(str) {
  if (!str) return []
  return str
    .replace(/2G, 3G và 4G/g, '2G__COMMA__ 3G và 4G')
    .split(',')
    .map((s) => s.replace(/__COMMA__/g, ',').trim())
    .filter(Boolean)
}

function openCreateProd() {
  prodEditing.value = false
  Object.assign(prodForm, { id: null, ten_san_pham_vn: '', ten_san_pham_en: '', ma_s: 'A', qcvn: [] })
  prodDialog.value = true
}

function openEditProd(row) {
  prodEditing.value = true
  Object.assign(prodForm, {
    id: row.id,
    ten_san_pham_vn: row.ten_san_pham_vn || '',
    ten_san_pham_en: row.ten_san_pham_en || '',
    ma_s: row.ma_s || 'A',
    qcvn: splitQcvn(row.qcvn),
  })
  prodDialog.value = true
}

async function saveProd() {
  prodSaving.value = true
  try {
    if (prodEditing.value) {
      await http.put(`/catalogs/products/${prodForm.id}`, { ...prodForm })
    } else {
      await http.post('/catalogs/products', { ...prodForm })
    }
    prodDialog.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu tên sản phẩm.', life: 3000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    prodSaving.value = false
  }
}

function approveProd(row) {
  const next = row.duyet === 'Đã duyệt' ? 'Chưa duyệt' : 'Đã duyệt'
  confirm.require({
    message: `Chuyển trạng thái "${row.ten_san_pham_vn}" sang "${next}"?`,
    header: 'Phê duyệt sản phẩm',
    icon: 'pi pi-check-circle',
    accept: async () => {
      try {
        await http.post(`/catalogs/products/${row.id}/approve`, { duyet: next })
        toast.add({ severity: 'success', summary: 'Thành công', detail: `Đã chuyển sang ${next}.`, life: 3000 })
        await loadData()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function deleteProd(row) {
  confirm.require({
    message: `Xóa tên sản phẩm "${row.ten_san_pham_vn}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/products/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa tên sản phẩm.', life: 3000 })
        await loadData()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function openCreateGrp() {
  grpEditing.value = false
  Object.assign(grpForm, { id: null, nhom_sp: '', ten_sp: '', ma_nhom: '', ma_sp: '', ghi_chu: '' })
  grpDialog.value = true
}

function openEditGrp(row) {
  grpEditing.value = true
  Object.assign(grpForm, { ...row })
  grpDialog.value = true
}

async function saveGrp() {
  grpSaving.value = true
  try {
    if (grpEditing.value) {
      await http.put(`/catalogs/product-groups/${grpForm.id}`, { ...grpForm })
    } else {
      await http.post('/catalogs/product-groups', { ...grpForm })
    }
    grpDialog.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu nhóm sản phẩm.', life: 3000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    grpSaving.value = false
  }
}

function deleteGrp(row) {
  confirm.require({
    message: `Xóa nhóm sản phẩm "${row.ten_sp}" (${row.ma_nhom}${row.ma_sp})?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/product-groups/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa nhóm sản phẩm.', life: 3000 })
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
  <div class="bg-white rounded-xl border border-slate-200 p-4">
    <Tabs value="0">
      <TabList>
        <Tab value="0">Danh mục Tên sản phẩm</Tab>
        <Tab value="1">Bảng mã Nhóm sản phẩm (PPP)</Tab>
      </TabList>
      <TabPanels>
        <TabPanel value="0">
          <div class="space-y-4 pt-3">
            <div class="flex flex-wrap items-center justify-between gap-3">
              <div class="flex flex-wrap items-center gap-2">
                <InputText v-model="filters.q" placeholder="Tìm tên sản phẩm, QCVN..." class="w-64" @keyup.enter="loadData" />
                <Select
                  v-model="filters.duyet"
                  :options="[
                    { label: 'Tất cả trạng thái', value: '' },
                    { label: 'Chưa duyệt', value: 'Chưa duyệt' },
                    { label: 'Đã duyệt', value: 'Đã duyệt' },
                  ]"
                  option-label="label"
                  option-value="value"
                  class="w-44"
                  @change="loadData"
                />
                <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined size="small" @click="loadData" />
              </div>
              <Button v-permission="'catalog.product.create'" icon="pi pi-plus" label="Thêm Tên sản phẩm" size="small" @click="openCreateProd" />
            </div>

            <DataTable :value="items" :loading="loading" paginator :rows="20" striped-rows size="small" responsive-layout="scroll">
              <Column field="id" header="ID" style="width: 65px" />
              <Column header="Tên sản phẩm" style="min-width: 240px">
                <template #body="{ data }">
                  <div class="font-semibold text-slate-800">{{ data.ten_san_pham_vn }}</div>
                  <div v-if="data.ten_san_pham_en" class="text-xs text-slate-500 italic">{{ data.ten_san_pham_en }}</div>
                </template>
              </Column>
              <Column field="ma_s" header="Mã S" style="width: 80px" />
              <Column field="qcvn" header="QCVN mặc định" style="min-width: 220px" />
              <Column header="Duyệt" style="width: 115px">
                <template #body="{ data }">
                  <Tag :value="data.duyet" :severity="data.duyet === 'Đã duyệt' ? 'success' : 'warn'" />
                </template>
              </Column>
              <Column header="Thao tác" style="width: 145px">
                <template #body="{ data }">
                  <div class="flex gap-1">
                    <Button v-permission="'catalog.product.approve'" icon="pi pi-check" text rounded size="small" severity="success" title="Duyệt / Bỏ duyệt" @click="approveProd(data)" />
                    <Button v-permission="'catalog.product.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEditProd(data)" />
                    <Button v-permission="'catalog.product.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteProd(data)" />
                  </div>
                </template>
              </Column>
            </DataTable>
          </div>
        </TabPanel>

        <TabPanel value="1">
          <div class="space-y-4 pt-3">
            <div class="flex justify-end">
              <Button v-permission="'catalog.product.edit'" icon="pi pi-plus" label="Thêm Nhóm SP" size="small" @click="openCreateGrp" />
            </div>
            <DataTable :value="groups" :loading="loading" paginator :rows="20" striped-rows size="small">
              <Column field="id" header="ID" style="width: 65px" />
              <Column field="nhom_sp" header="Nhóm sản phẩm" />
              <Column field="ten_sp" header="Tiền tố Tên SP khớp" />
              <Column field="ma_nhom" header="Mã nhóm" style="width: 100px" />
              <Column field="ma_sp" header="Mã SP" style="width: 90px" />
              <Column field="ghi_chu" header="Ghi chú" />
              <Column header="Thao tác" style="width: 110px">
                <template #body="{ data }">
                  <div class="flex gap-1">
                    <Button v-permission="'catalog.product.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEditGrp(data)" />
                    <Button v-permission="'catalog.product.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteGrp(data)" />
                  </div>
                </template>
              </Column>
            </DataTable>
          </div>
        </TabPanel>
      </TabPanels>
    </Tabs>

    <!-- Modal Tên SP -->
    <Dialog v-model:visible="prodDialog" modal :header="prodEditing ? 'Sửa Tên sản phẩm' : 'Thêm Tên sản phẩm'" class="w-full max-w-xl mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên sản phẩm (Tiếng Việt) *</label>
          <InputText v-model="prodForm.ten_san_pham_vn" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên sản phẩm (Tiếng Anh)</label>
          <InputText v-model="prodForm.ten_san_pham_en" fluid />
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Mã loại hình (S)</label>
            <InputText v-model="prodForm.ma_s" maxlength="5" fluid />
          </div>
          <div class="col-span-2 flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">QCVN áp dụng mặc định</label>
            <MultiSelect v-model="prodForm.qcvn" :options="qcvnOptions" filter display="chip" placeholder="Chọn các QCVN" fluid />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="prodDialog = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="prodSaving" @click="saveProd" />
        </div>
      </div>
    </Dialog>

    <!-- Modal Nhóm SP -->
    <Dialog v-model:visible="grpDialog" modal :header="grpEditing ? 'Sửa Nhóm sản phẩm' : 'Thêm Nhóm sản phẩm'" class="w-full max-w-lg mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Nhóm sản phẩm *</label>
          <InputText v-model="grpForm.nhom_sp" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tiền tố tên sản phẩm *</label>
          <InputText v-model="grpForm.ten_sp" fluid />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Mã nhóm *</label>
            <InputText v-model="grpForm.ma_nhom" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Mã SP *</label>
            <InputText v-model="grpForm.ma_sp" fluid />
          </div>
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Ghi chú</label>
          <InputText v-model="grpForm.ghi_chu" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="grpDialog = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="grpSaving" @click="saveGrp" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
