<script setup>
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import Menu from 'primevue/menu'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'
import { usePermission } from '@/composables/usePermission'

const toast = useToast()
const confirm = useConfirm()
const { can } = usePermission()

// ===== Level 1: tbldn1 =====
const loadingDn1 = ref(false)
const dn1List = ref([])
const quymoOptions = ref([])
const selectedDn1 = ref(null)
const dn1Filters = reactive({ q: '', duyet: '', pending_code: false, page: 1, per_page: 20 })

const dn1Dialog = ref(false)
const dn1Editing = ref(false)
const dn1Saving = ref(false)
const dn1Form = reactive({
  id: null,
  don_vi_de_nghi_cnhq_vn: '',
  don_vi_de_nghi_cnhq_en: '',
  ma_so_dn: '',
  dia_chi_dang_ky_kinh_doanh: '',
  dia_chi_en: '',
  email_nhan_hoa_don: '',
  quoc_gia: 'Việt Nam',
  quymo: '',
})

// ===== CODE modal =====
const codeDialog = ref(false)
const codeSaving = ref(false)
const codePreview = ref(null)
const codeForm = reactive({ area_prefix: '', tenviettat: 'TQC', ngayindau: '' })

// ===== Portal Account modal =====
const portalDialog = ref(false)
const portalSaving = ref(false)
const portalEnterprise = ref(null)
const portalResult = ref(null)
const portalForm = reactive({
  portal_username: '',
  portal_email: '',
  portal_password: '',
  portal_status: 'Enable',
  send_email: true,
})
const portalStatusOptions = [
  { label: 'Hoạt động (Enable)', value: 'Enable' },
  { label: 'Tạm khóa (Disable)', value: 'Disable' },
]

// Popup Menu 3 chấm dọc cho bảng Doanh nghiệp
const dn1MenuRef = ref(null)
const dn1MenuItems = ref([])

function buildDn1MenuItems(row) {
  const isApproved = row.duyet === 'Đã duyệt'
  const hasCode = Boolean(row.maquanly)
  return [
    {
      label: isApproved ? 'Bỏ duyệt doanh nghiệp' : 'Duyệt doanh nghiệp',
      icon: isApproved ? 'pi pi-times-circle' : 'pi pi-check',
      disabled: !can('catalog.dn.approve'),
      command: () => toggleApproveDn1(row),
    },
    {
      label: 'Cấp / Quản lý tài khoản Online',
      icon: 'pi pi-key',
      disabled: (!can('catalog.dn.edit') && !can('system.user.manage')) || !isApproved,
      command: () => openPortalDialog(row),
    },
    {
      label: 'Yêu cầu cấp CODE',
      icon: 'pi pi-send',
      disabled: !can('catalog.dn.request_code') || hasCode,
      command: () => requestCode(row),
    },
    {
      label: 'Cấp / Sửa mã CODE',
      icon: 'pi pi-qrcode',
      disabled: !can('catalog.dn.issue_code'),
      command: () => openCodeDialog(row),
    },
    {
      label: 'Sửa thông tin DN',
      icon: 'pi pi-pencil',
      disabled: !can('catalog.dn.edit'),
      command: () => openEditDn1(row),
    },
    { separator: true },
    {
      label: 'Xóa doanh nghiệp',
      icon: 'pi pi-trash',
      disabled: !can('catalog.dn.delete') || hasCode,
      command: () => deleteDn1(row),
    },
  ]
}

function toggleDn1Menu(event, row) {
  dn1MenuItems.value = buildDn1MenuItems(row)
  dn1MenuRef.value?.toggle(event)
}

// ===== Level 2: tbldn2 =====
const loadingDn2 = ref(false)
const dn2List = ref([])
const selectedDn2 = ref(null)
const dn2Dialog = ref(false)
const dn2Editing = ref(false)
const dn2Saving = ref(false)
const dn2Form = reactive({
  id: null,
  ten_don_vi_bao_phi: '',
  ma_so_dn_bao_phi: '',
  dia_chi_dkkd_don_vi_bao_phi: '',
  email_dvbp: '',
})

// ===== Level 3: tbldn3 =====
const loadingDn3 = ref(false)
const dn3List = ref([])
const dn3Dialog = ref(false)
const dn3Editing = ref(false)
const dn3Saving = ref(false)
const dn3Form = reactive({
  id: null,
  nguoi_lien_he: '',
  so_dien_thoai: '',
  email_nlh: '',
  cccd: '',
})

async function loadDn1() {
  loadingDn1.value = true
  try {
    const data = await http.get('/catalogs/enterprises', {
      params: {
        q: dn1Filters.q,
        duyet: dn1Filters.duyet,
        pending_code: dn1Filters.pending_code ? '1' : '',
        page: dn1Filters.page,
        per_page: dn1Filters.per_page,
      },
    })
    dn1List.value = data.items || []
    if (Array.isArray(data.quymo_options)) {
      quymoOptions.value = data.quymo_options
    }
    if (selectedDn1.value) {
      const updated = dn1List.value.find((x) => x.id === selectedDn1.value.id)
      if (updated) {
        selectedDn1.value = updated
      } else {
        selectedDn1.value = null
        dn2List.value = []
        selectedDn2.value = null
        dn3List.value = []
      }
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loadingDn1.value = false
  }
}

async function onSelectDn1(row) {
  selectedDn1.value = row
  selectedDn2.value = null
  dn3List.value = []
  if (row?.id) {
    await loadDn2(row.id)
  } else {
    dn2List.value = []
  }
}

async function loadDn2(dn1Id) {
  loadingDn2.value = true
  try {
    const data = await http.get(`/catalogs/enterprises/${dn1Id}/billing-units`)
    dn2List.value = data.items || []
    if (dn2List.value.length > 0) {
      await onSelectDn2(dn2List.value[0])
    } else {
      selectedDn2.value = null
      dn3List.value = []
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loadingDn2.value = false
  }
}

async function onSelectDn2(row) {
  selectedDn2.value = row
  if (row?.id) {
    await loadDn3(row.id)
  } else {
    dn3List.value = []
  }
}

async function loadDn3(dn2Id) {
  loadingDn3.value = true
  try {
    const data = await http.get(`/catalogs/billing-units/${dn2Id}/contacts`)
    dn3List.value = data.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loadingDn3.value = false
  }
}

// ===== CRUD DN1 =====
function openCreateDn1() {
  dn1Editing.value = false
  Object.assign(dn1Form, {
    id: null,
    don_vi_de_nghi_cnhq_vn: '',
    don_vi_de_nghi_cnhq_en: '',
    ma_so_dn: '',
    dia_chi_dang_ky_kinh_doanh: '',
    dia_chi_en: '',
    email_nhan_hoa_don: '',
    quoc_gia: 'Việt Nam',
    quymo: '',
  })
  dn1Dialog.value = true
}

function openEditDn1(row) {
  dn1Editing.value = true
  Object.assign(dn1Form, {
    id: row.id,
    don_vi_de_nghi_cnhq_vn: row.don_vi_de_nghi_cnhq_vn || '',
    don_vi_de_nghi_cnhq_en: row.don_vi_de_nghi_cnhq_en || '',
    ma_so_dn: row.ma_so_dn || '',
    dia_chi_dang_ky_kinh_doanh: row.dia_chi_dang_ky_kinh_doanh || '',
    dia_chi_en: row.dia_chi_en || '',
    email_nhan_hoa_don: row.email_nhan_hoa_don || '',
    quoc_gia: row.quoc_gia || 'Việt Nam',
    quymo: row.quymo || '',
  })
  dn1Dialog.value = true
}

async function saveDn1() {
  dn1Saving.value = true
  try {
    if (dn1Editing.value) {
      await http.put(`/catalogs/enterprises/${dn1Form.id}`, { ...dn1Form })
      toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã cập nhật doanh nghiệp.', life: 3000 })
    } else {
      await http.post('/catalogs/enterprises', { ...dn1Form })
      toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã thêm doanh nghiệp mới.', life: 3000 })
    }
    dn1Dialog.value = false
    await loadDn1()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    dn1Saving.value = false
  }
}

function toggleApproveDn1(row) {
  const nextStatus = row.duyet === 'Đã duyệt' ? 'Chưa duyệt' : 'Đã duyệt'
  confirm.require({
    message: `Chuyển trạng thái doanh nghiệp "${row.don_vi_de_nghi_cnhq_vn}" sang "${nextStatus}"?`,
    header: 'Xác nhận phê duyệt',
    icon: 'pi pi-check-circle',
    accept: async () => {
      try {
        await http.post(`/catalogs/enterprises/${row.id}/approve`, { duyet: nextStatus })
        toast.add({ severity: 'success', summary: 'Thành công', detail: `Đã chuyển sang ${nextStatus}.`, life: 3000 })
        await loadDn1()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function deleteDn1(row) {
  confirm.require({
    message: `Xác nhận xóa doanh nghiệp "${row.don_vi_de_nghi_cnhq_vn}" cùng toàn bộ ĐVBP & Người liên hệ trực thuộc?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/enterprises/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa doanh nghiệp.', life: 3000 })
        await loadDn1()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

async function requestCode(row) {
  try {
    const res = await http.post(`/catalogs/enterprises/${row.id}/request-code`, {})
    toast.add({ severity: 'success', summary: 'Đã gửi yêu cầu', detail: res.message, life: 3500 })
    await loadDn1()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  }
}

async function openCodeDialog(row) {
  try {
    const data = await http.get(`/catalogs/enterprises/${row.id}/code-preview`)
    codePreview.value = data
    codeForm.area_prefix = data.suggested_prefix || 'INT'
    codeForm.tenviettat = data.enterprise?.tenviettat || 'TQC'
    codeForm.ngayindau = data.enterprise?.ngayindau || ''
    codeDialog.value = true
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  }
}

async function submitCode() {
  if (!codePreview.value?.enterprise?.id) return
  codeSaving.value = true
  try {
    const res = await http.post(`/catalogs/enterprises/${codePreview.value.enterprise.id}/code`, { ...codeForm })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3500 })
    codeDialog.value = false
    await loadDn1()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    codeSaving.value = false
  }
}

function confirmDeleteCode() {
  const ent = codePreview.value?.enterprise
  if (!ent) return
  confirm.require({
    message: `Xác nhận xóa mã CODE "${ent.maquanly}" của doanh nghiệp "${ent.don_vi_de_nghi_cnhq_vn}"?`,
    header: 'Xóa mã CODE',
    icon: 'pi pi-exclamation-triangle',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/enterprises/${ent.id}/code`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa mã CODE.', life: 3000 })
        codeDialog.value = false
        await loadDn1()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function openPortalDialog(row) {
  portalEnterprise.value = row
  portalResult.value = null
  const defaultEmail = (row.portal_email || row.email_nhan_hoa_don || '').trim()
  const defaultUsername = (row.portal_username || defaultEmail || row.ma_so_dn || '').trim()
  Object.assign(portalForm, {
    portal_username: defaultUsername,
    portal_email: defaultEmail,
    portal_password: '',
    portal_status: row.portal_status === 'Disable' ? 'Disable' : 'Enable',
    send_email: true,
  })
  portalDialog.value = true
}

async function savePortalAccount() {
  if (!portalEnterprise.value?.id) return
  portalSaving.value = true
  portalResult.value = null
  try {
    const res = await http.post(`/catalogs/enterprises/${portalEnterprise.value.id}/portal-account`, {
      ...portalForm,
    })
    portalResult.value = res
    toast.add({
      severity: res.email_error ? 'warn' : 'success',
      summary: 'Cấp tài khoản Online',
      detail: res.message,
      life: 5000,
    })
    await loadDn1()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4500 })
  } finally {
    portalSaving.value = false
  }
}

// ===== CRUD DN2 =====
function openCreateDn2() {
  dn2Editing.value = false
  Object.assign(dn2Form, { id: null, ten_don_vi_bao_phi: '', ma_so_dn_bao_phi: '', dia_chi_dkkd_don_vi_bao_phi: '', email_dvbp: '' })
  dn2Dialog.value = true
}

function openEditDn2(row) {
  dn2Editing.value = true
  Object.assign(dn2Form, {
    id: row.id,
    ten_don_vi_bao_phi: row.ten_don_vi_bao_phi || '',
    ma_so_dn_bao_phi: row.ma_so_dn_bao_phi || '',
    dia_chi_dkkd_don_vi_bao_phi: row.dia_chi_dkkd_don_vi_bao_phi || '',
    email_dvbp: row.email_dvbp || '',
  })
  dn2Dialog.value = true
}

async function copyDn1ToDn2() {
  if (!selectedDn1.value) return
  try {
    await http.post(`/catalogs/enterprises/${selectedDn1.value.id}/billing-units`, { copy_from_dn1: true })
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã sao chép DN đề nghị sang Đơn vị báo phí.', life: 3000 })
    await loadDn2(selectedDn1.value.id)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  }
}

async function saveDn2() {
  if (!selectedDn1.value) return
  dn2Saving.value = true
  try {
    if (dn2Editing.value) {
      await http.put(`/catalogs/billing-units/${dn2Form.id}`, { ...dn2Form })
    } else {
      await http.post(`/catalogs/enterprises/${selectedDn1.value.id}/billing-units`, { ...dn2Form })
    }
    dn2Dialog.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu đơn vị báo phí.', life: 3000 })
    await loadDn2(selectedDn1.value.id)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    dn2Saving.value = false
  }
}

function deleteDn2(row) {
  confirm.require({
    message: `Xóa đơn vị báo phí "${row.ten_don_vi_bao_phi}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/billing-units/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa đơn vị báo phí.', life: 3000 })
        await loadDn2(selectedDn1.value.id)
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

// ===== CRUD DN3 =====
function openCreateDn3() {
  dn3Editing.value = false
  Object.assign(dn3Form, { id: null, nguoi_lien_he: '', so_dien_thoai: '', email_nlh: '', cccd: '' })
  dn3Dialog.value = true
}

function openEditDn3(row) {
  dn3Editing.value = true
  Object.assign(dn3Form, {
    id: row.id,
    nguoi_lien_he: row.nguoi_lien_he || '',
    so_dien_thoai: row.so_dien_thoai || '',
    email_nlh: row.email_nlh || '',
    cccd: row.cccd || '',
  })
  dn3Dialog.value = true
}

async function saveDn3() {
  if (!selectedDn2.value) return
  dn3Saving.value = true
  try {
    if (dn3Editing.value) {
      await http.put(`/catalogs/contacts/${dn3Form.id}`, { ...dn3Form })
    } else {
      await http.post(`/catalogs/billing-units/${selectedDn2.value.id}/contacts`, { ...dn3Form })
    }
    dn3Dialog.value = false
    toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã lưu người liên hệ.', life: 3000 })
    await loadDn3(selectedDn2.value.id)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    dn3Saving.value = false
  }
}

function deleteDn3(row) {
  confirm.require({
    message: `Xóa người liên hệ "${row.nguoi_lien_he}"?`,
    header: 'Xác nhận xóa',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    accept: async () => {
      try {
        await http.delete(`/catalogs/contacts/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa người liên hệ.', life: 3000 })
        await loadDn3(selectedDn2.value.id)
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

onMounted(loadDn1)
</script>

<template>
  <div class="space-y-4">
    <!-- Cấp 1: Doanh nghiệp đề nghị CNHQ (tbldn1) -->
    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <div class="p-4 border-b border-slate-100 flex flex-wrap items-center justify-between gap-3">
        <div class="flex flex-wrap items-center gap-2">
          <InputText v-model="dn1Filters.q" placeholder="Tìm tên DN, MST, mã CODE..." class="w-64" @keyup.enter="dn1Filters.page = 1; loadDn1()" />
          <Select
            v-model="dn1Filters.duyet"
            :options="[
              { label: 'Tất cả duyệt', value: '' },
              { label: 'Chưa duyệt', value: 'Chưa duyệt' },
              { label: 'Đã duyệt', value: 'Đã duyệt' },
            ]"
            option-label="label"
            option-value="value"
            class="w-40"
            @change="dn1Filters.page = 1; loadDn1()"
          />
          <label class="flex items-center gap-1.5 text-xs text-slate-700 cursor-pointer px-2">
            <Checkbox v-model="dn1Filters.pending_code" :binary="true" @change="dn1Filters.page = 1; loadDn1()" />
            <span>Chờ cấp CODE</span>
          </label>
          <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined size="small" @click="dn1Filters.page = 1; loadDn1()" />
        </div>
        <Button v-permission="'catalog.dn.create'" icon="pi pi-plus" label="Thêm Doanh nghiệp" size="small" @click="openCreateDn1" />
      </div>

      <DataTable
        :value="dn1List"
        :loading="loadingDn1"
        selection-mode="single"
        :selection="selectedDn1"
        data-key="id"
        striped-rows
        size="small"
        responsive-layout="scroll"
        @update:selection="onSelectDn1"
      >
        <Column field="id" header="ID" style="width: 65px" />
        <Column header="Doanh nghiệp đề nghị CNHQ" style="min-width: 260px">
          <template #body="{ data }">
            <div class="font-semibold text-slate-800">{{ data.don_vi_de_nghi_cnhq_vn }}</div>
            <div v-if="data.don_vi_de_nghi_cnhq_en" class="text-xs text-slate-500 italic">{{ data.don_vi_de_nghi_cnhq_en }}</div>
            <div class="text-xs text-slate-500 mt-0.5">{{ data.dia_chi_dang_ky_kinh_doanh }}</div>
          </template>
        </Column>
        <Column field="ma_so_dn" header="MST" style="width: 130px" />
        <Column header="Quy mô DN" style="width: 120px">
          <template #body="{ data }">
            <Tag v-if="data.quymo" :value="data.quymo" severity="info" />
            <span v-else class="text-xs text-slate-400">—</span>
          </template>
        </Column>
        <Column header="Mã CODE / Dấu CR" style="width: 165px">
          <template #body="{ data }">
            <div v-if="data.maquanly">
              <Tag :value="data.maquanly" severity="success" class="font-mono" />
              <div v-if="data.ngayindau" class="text-[11px] text-slate-500 mt-0.5">In dấu: {{ data.ngayindau }}</div>
            </div>
            <Tag v-else-if="data.ngaydenghi" value="Đang chờ cấp CODE" severity="warn" class="!text-[11px]" />
            <span v-else class="text-xs text-slate-400">Chưa cấp</span>
          </template>
        </Column>
        <Column header="Duyệt" style="width: 115px">
          <template #body="{ data }">
            <Tag :value="data.duyet" :severity="data.duyet === 'Đã duyệt' ? 'success' : 'warn'" />
          </template>
        </Column>
        <Column header="Tài khoản Online" style="width: 175px">
          <template #body="{ data }">
            <div v-if="data.portal_username" class="space-y-0.5">
              <div class="flex items-center gap-1">
                <Tag
                  :value="data.portal_status === 'Enable' ? 'Đã cấp' : 'Tạm khóa'"
                  :severity="data.portal_status === 'Enable' ? 'success' : 'danger'"
                />
                <Tag v-if="data.portal_must_change_password" value="Chưa đổi MK" severity="warn" />
              </div>
              <div class="text-xs text-slate-600 truncate max-w-[160px]" :title="data.portal_username">
                {{ data.portal_username }}
              </div>
            </div>
            <span v-else class="text-xs text-slate-400">Chưa cấp</span>
          </template>
        </Column>
        <Column header="Thao tác" style="width: 80px">
          <template #body="{ data }">
            <div class="flex justify-center">
              <Button
                icon="pi pi-ellipsis-v"
                text
                rounded
                size="small"
                severity="secondary"
                aria-haspopup="true"
                aria-controls="dn1_row_menu"
                title="Chọn thao tác"
                @click.stop="toggleDn1Menu($event, data)"
              />
            </div>
          </template>
        </Column>
      </DataTable>

      <Menu id="dn1_row_menu" ref="dn1MenuRef" :model="dn1MenuItems" :popup="true" />

      <div class="p-3 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
        <span>Trang {{ dn1Filters.page }} · Bấm chọn 1 doanh nghiệp để xem Đơn vị báo phí &amp; Người liên hệ bên dưới</span>
        <div class="flex gap-2">
          <Button icon="pi pi-chevron-left" label="Trước" size="small" severity="secondary" outlined :disabled="dn1Filters.page <= 1" @click="dn1Filters.page--; loadDn1()" />
          <Button icon="pi pi-chevron-right" icon-pos="right" label="Sau" size="small" severity="secondary" outlined :disabled="dn1List.length < dn1Filters.per_page" @click="dn1Filters.page++; loadDn1()" />
        </div>
      </div>
    </div>

    <!-- Cấp 2 & Cấp 3: Đơn vị báo phí (tbldn2) & Người liên hệ (tbldn3) -->
    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <!-- Cấp 2 -->
      <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
        <div class="p-3.5 border-b border-slate-100 flex items-center justify-between gap-2 bg-slate-50/70">
          <div class="min-w-0">
            <div class="text-sm font-bold text-slate-800">Cấp 2: Đơn vị báo phí</div>
            <div class="text-xs text-slate-500 truncate">{{ selectedDn1 ? selectedDn1.don_vi_de_nghi_cnhq_vn : 'Chưa chọn doanh nghiệp cấp 1' }}</div>
          </div>
          <div v-if="selectedDn1" class="flex gap-1.5 shrink-0">
            <Button v-permission="'catalog.dn.create'" icon="pi pi-copy" label="Từ DN1" size="small" severity="secondary" outlined @click="copyDn1ToDn2" />
            <Button v-permission="'catalog.dn.create'" icon="pi pi-plus" label="Thêm" size="small" @click="openCreateDn2" />
          </div>
        </div>

        <DataTable
          :value="dn2List"
          :loading="loadingDn2"
          selection-mode="single"
          :selection="selectedDn2"
          data-key="id"
          striped-rows
          size="small"
          @update:selection="onSelectDn2"
        >
          <template #empty><div class="p-4 text-center text-xs text-slate-400">Chưa có đơn vị báo phí.</div></template>
          <Column header="Đơn vị báo phí">
            <template #body="{ data }">
              <div class="font-medium text-slate-800 text-sm">{{ data.ten_don_vi_bao_phi }}</div>
              <div class="text-xs text-slate-500">MST: {{ data.ma_so_dn_bao_phi || '—' }} · {{ data.email_dvbp || '—' }}</div>
            </template>
          </Column>
          <Column header="" style="width: 90px">
            <template #body="{ data }">
              <div class="flex gap-1">
                <Button v-permission="'catalog.dn.edit'" icon="pi pi-pencil" text rounded size="small" @click.stop="openEditDn2(data)" />
                <Button v-permission="'catalog.dn.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click.stop="deleteDn2(data)" />
              </div>
            </template>
          </Column>
        </DataTable>
      </div>

      <!-- Cấp 3 -->
      <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
        <div class="p-3.5 border-b border-slate-100 flex items-center justify-between gap-2 bg-slate-50/70">
          <div class="min-w-0">
            <div class="text-sm font-bold text-slate-800">Cấp 3: Người liên hệ</div>
            <div class="text-xs text-slate-500 truncate">{{ selectedDn2 ? selectedDn2.ten_don_vi_bao_phi : 'Chưa chọn đơn vị báo phí cấp 2' }}</div>
          </div>
          <Button v-if="selectedDn2" v-permission="'catalog.dn.create'" icon="pi pi-plus" label="Thêm" size="small" @click="openCreateDn3" />
        </div>

        <DataTable :value="dn3List" :loading="loadingDn3" striped-rows size="small">
          <template #empty><div class="p-4 text-center text-xs text-slate-400">Chưa có người liên hệ.</div></template>
          <Column header="Người liên hệ">
            <template #body="{ data }">
              <div class="font-medium text-slate-800 text-sm">{{ data.nguoi_lien_he }}</div>
              <div class="text-xs text-slate-500">SĐT: {{ data.so_dien_thoai || '—' }} · Email: {{ data.email_nlh || '—' }} · CCCD: {{ data.cccd || '—' }}</div>
            </template>
          </Column>
          <Column header="" style="width: 90px">
            <template #body="{ data }">
              <div class="flex gap-1">
                <Button v-permission="'catalog.dn.edit'" icon="pi pi-pencil" text rounded size="small" @click="openEditDn3(data)" />
                <Button v-permission="'catalog.dn.delete'" icon="pi pi-trash" text rounded size="small" severity="danger" @click="deleteDn3(data)" />
              </div>
            </template>
          </Column>
        </DataTable>
      </div>
    </div>

    <!-- Modal DN1 -->
    <Dialog v-model:visible="dn1Dialog" modal :header="dn1Editing ? 'Sửa Doanh nghiệp' : 'Thêm Doanh nghiệp mới'" class="w-full max-w-2xl mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên doanh nghiệp (Tiếng Việt) *</label>
          <InputText v-model="dn1Form.don_vi_de_nghi_cnhq_vn" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên doanh nghiệp (Tiếng Anh)</label>
          <InputText v-model="dn1Form.don_vi_de_nghi_cnhq_en" fluid />
        </div>
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Mã số doanh nghiệp / MST</label>
            <InputText v-model="dn1Form.ma_so_dn" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Email nhận hóa đơn</label>
            <InputText v-model="dn1Form.email_nhan_hoa_don" fluid />
          </div>
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Địa chỉ ĐKKD (Tiếng Việt)</label>
          <InputText v-model="dn1Form.dia_chi_dang_ky_kinh_doanh" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Địa chỉ ĐKKD (Tiếng Anh)</label>
          <InputText v-model="dn1Form.dia_chi_en" fluid />
        </div>
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Quốc gia</label>
            <InputText v-model="dn1Form.quoc_gia" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Quy mô nhân sự (bắt buộc cho PT3 không ISO)</label>
            <Select
              v-model="dn1Form.quymo"
              :options="quymoOptions"
              :option-label="(o) => `${o.quymo} nhân sự (${Number(o.dongia || 0) > 0 ? Number(o.dongia).toLocaleString('vi-VN') + ' đ' : 'Thỏa thuận'})`"
              option-value="quymo"
              placeholder="Chọn bậc quy mô nhân sự..."
              show-clear
              fluid
            />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dn1Dialog = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="dn1Saving" @click="saveDn1" />
        </div>
      </div>
    </Dialog>

    <!-- Modal Cấp / Sửa CODE nguyên tử -->
    <Dialog v-model:visible="codeDialog" modal header="Cấp / Quản lý mã CODE doanh nghiệp (Nguyên tử FOR UPDATE)" class="w-full max-w-lg mx-4">
      <div v-if="codePreview" class="space-y-4 pt-1">
        <div class="p-3 bg-slate-50 rounded-lg border border-slate-200 text-sm">
          <div class="font-bold text-slate-800">{{ codePreview.enterprise.don_vi_de_nghi_cnhq_vn }}</div>
          <div class="text-xs text-slate-500 mt-0.5">{{ codePreview.enterprise.dia_chi_dang_ky_kinh_doanh }}</div>
          <div class="text-xs text-blue-700 mt-2">
            Số lớn nhất hiện hành: Trong nước <strong>{{ codePreview.current_max_vn }}</strong> · Nước ngoài <strong>{{ codePreview.current_max_int }}</strong>
          </div>
        </div>

        <Message v-if="codePreview.enterprise.maquanly" severity="success" :closable="false">
          Doanh nghiệp đã được cấp CODE: <strong class="font-mono">{{ codePreview.enterprise.maquanly }}</strong>. Bạn có thể cập nhật ngày in dấu hợp quy hoặc xóa CODE.
        </Message>

        <div v-if="!codePreview.enterprise.maquanly" class="flex flex-col gap-1.5">
          <label class="text-xs font-semibold text-slate-600">Mã khu vực (gợi ý tự động: {{ codePreview.suggested_prefix }})</label>
          <Select
            v-model="codeForm.area_prefix"
            :options="[{ tinh: 'Nước ngoài (INT)', makhuvuc: 'INT' }, ...(codePreview.areas || [])]"
            :option-label="(o) => `${o.makhuvuc} — ${o.tinh}`"
            option-value="makhuvuc"
            filter
            editable
            fluid
          />
        </div>

        <div class="grid grid-cols-2 gap-3">
          <div class="flex flex-col gap-1.5">
            <label class="text-xs font-semibold text-slate-600">Tên viết tắt (NAME)</label>
            <InputText v-model="codeForm.tenviettat" fluid />
          </div>
          <div class="flex flex-col gap-1.5">
            <label class="text-xs font-semibold text-slate-600">Ngày bắt đầu in dấu CR</label>
            <InputText v-model="codeForm.ngayindau" type="date" fluid />
          </div>
        </div>

        <div class="flex items-center justify-between pt-2 border-t border-slate-100">
          <Button
            v-if="codePreview.enterprise.maquanly"
            label="Xóa CODE"
            icon="pi pi-trash"
            severity="danger"
            outlined
            @click="confirmDeleteCode"
          />
          <span v-else />
          <div class="flex gap-2">
            <Button label="Đóng" severity="secondary" text @click="codeDialog = false" />
            <Button
              :label="codePreview.enterprise.maquanly ? 'Cập nhật ngày in dấu' : 'Cấp CODE ngay'"
              icon="pi pi-check"
              :loading="codeSaving"
              @click="submitCode"
            />
          </div>
        </div>
      </div>
    </Dialog>

    <!-- Modal DN2 -->
    <Dialog v-model:visible="dn2Dialog" modal :header="dn2Editing ? 'Sửa Đơn vị báo phí' : 'Thêm Đơn vị báo phí'" class="w-full max-w-lg mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Tên đơn vị báo phí *</label>
          <InputText v-model="dn2Form.ten_don_vi_bao_phi" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Mã số thuế ĐVBP</label>
          <InputText v-model="dn2Form.ma_so_dn_bao_phi" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Địa chỉ ĐKKD ĐVBP</label>
          <InputText v-model="dn2Form.dia_chi_dkkd_don_vi_bao_phi" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Email ĐVBP</label>
          <InputText v-model="dn2Form.email_dvbp" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dn2Dialog = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="dn2Saving" @click="saveDn2" />
        </div>
      </div>
    </Dialog>

    <!-- Modal DN3 -->
    <Dialog v-model:visible="dn3Dialog" modal :header="dn3Editing ? 'Sửa Người liên hệ' : 'Thêm Người liên hệ'" class="w-full max-w-md mx-4">
      <div class="space-y-3 pt-1">
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Họ tên người liên hệ *</label>
          <InputText v-model="dn3Form.nguoi_lien_he" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Số điện thoại</label>
          <InputText v-model="dn3Form.so_dien_thoai" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Email</label>
          <InputText v-model="dn3Form.email_nlh" fluid />
        </div>
        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Số CCCD</label>
          <InputText v-model="dn3Form.cccd" fluid />
        </div>
        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="dn3Dialog = false" />
          <Button label="Lưu" icon="pi pi-save" :loading="dn3Saving" @click="saveDn3" />
        </div>
      </div>
    </Dialog>

    <!-- Dialog Cấp tài khoản Cổng Khách hàng Online -->
    <Dialog v-model:visible="portalDialog" modal header="Tài khoản Cổng nộp hồ sơ Online" :style="{ width: '540px' }">
      <div v-if="portalEnterprise" class="space-y-3 text-[13px]">
        <div class="p-2.5 rounded-lg bg-slate-50 border border-slate-200 space-y-1">
          <div class="font-semibold text-slate-800">{{ portalEnterprise.don_vi_de_nghi_cnhq_vn }}</div>
          <div class="text-xs text-slate-500">MST: {{ portalEnterprise.ma_so_dn || 'Chưa có' }} · Địa chỉ: {{ portalEnterprise.dia_chi_dang_ky_kinh_doanh || '-' }}</div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block font-medium text-slate-700 mb-1">Tên đăng nhập (thường là Email) *</label>
            <InputText v-model="portalForm.portal_username" class="w-full" placeholder="khachhang@congty.vn" />
          </div>
          <div>
            <label class="block font-medium text-slate-700 mb-1">Email nhận thông báo &amp; mật khẩu *</label>
            <InputText v-model="portalForm.portal_email" type="email" class="w-full" placeholder="khachhang@congty.vn" />
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block font-medium text-slate-700 mb-1">Mật khẩu mặc định (để trống nếu giữ cũ / tự sinh)</label>
            <InputText v-model="portalForm.portal_password" class="w-full" placeholder="Để trống = tự sinh 10 ký tự" />
          </div>
          <div>
            <label class="block font-medium text-slate-700 mb-1">Trạng thái tài khoản</label>
            <Select
              v-model="portalForm.portal_status"
              :options="portalStatusOptions"
              optionLabel="label"
              optionValue="value"
              class="w-full"
            />
          </div>
        </div>

        <label class="flex items-center gap-2 cursor-pointer pt-1">
          <Checkbox v-model="portalForm.send_email" :binary="true" />
          <span class="text-slate-700">Gửi email thông báo tên đăng nhập &amp; mật khẩu mặc định cho khách hàng</span>
        </label>

        <Message severity="info" :closable="false">
          Khi cấp mới hoặc đặt lại mật khẩu, khách hàng sẽ bắt buộc đổi mật khẩu mới ngay sau lần đăng nhập đầu tiên trước khi nộp hồ sơ.
        </Message>

        <div v-if="portalResult" class="p-3 rounded-lg border border-emerald-200 bg-emerald-50 space-y-1 text-slate-800">
          <div class="font-semibold text-emerald-800">{{ portalResult.message }}</div>
          <div class="text-xs">Tài khoản: <span class="font-mono font-semibold">{{ portalResult.portal_username }}</span></div>
          <div v-if="portalResult.temporary_password" class="text-xs">
            Mật khẩu mặc định: <span class="font-mono font-semibold text-rose-700">{{ portalResult.temporary_password }}</span>
          </div>
          <div v-if="portalResult.email_error" class="text-xs text-amber-700">
            Cảnh báo gửi email: {{ portalResult.email_error }}
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Đóng" severity="secondary" text @click="portalDialog = false" />
          <Button label="Lưu &amp; Cấp tài khoản" icon="pi pi-check" :loading="portalSaving" @click="savePortalAccount" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
