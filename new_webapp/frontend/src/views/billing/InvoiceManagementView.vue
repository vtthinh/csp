<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { usePermission } from '@/composables/usePermission'

const router = useRouter()
const toast = useToast()
const { can } = usePermission()

const loading = ref(false)
const savingAll = ref(false)
const items = ref([])
const totalRecords = ref(0)

const filters = reactive({
  paid: 'unpaid',
  ma_i: '',
  year: '',
  q: '',
  page: 1,
  per_page: 30,
})

const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
  { label: 'Khác (Q)', value: 'Q' },
]

const payMethods = ['Chuyển khoản', 'Tiền mặt', 'Bù trừ công nợ']
const canEditInvoices = computed(() => can('invoice.confirm_paid'))

function todayYmd() {
  return new Date().toISOString().slice(0, 10)
}

function formatMoney(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}

function hydrateRows(rawList) {
  return (rawList || []).map((row) => ({
    ...row,
    _edit_so_hd: row.so_hoa_don || '',
    _edit_ngay_hd: row.ngay_hoa_don || '',
    _edit_thanhtoan: row.thanhtoan || 'Chuyển khoản',
    _edit_so_tien_da_thu:
      row.so_tien_da_thu !== null && row.so_tien_da_thu !== undefined ? Number(row.so_tien_da_thu) : null,
    _dirty: false,
  }))
}

function isRowModified(row) {
  const origAmt =
    row.so_tien_da_thu !== null && row.so_tien_da_thu !== undefined ? Number(row.so_tien_da_thu) : null
  const curAmt =
    row._edit_so_tien_da_thu !== null && row._edit_so_tien_da_thu !== undefined && row._edit_so_tien_da_thu !== ''
      ? Number(row._edit_so_tien_da_thu)
      : null
  return (
    String(row._edit_so_hd || '').trim() !== String(row.so_hoa_don || '').trim() ||
    String(row._edit_ngay_hd || '').trim() !== String(row.ngay_hoa_don || '').trim() ||
    curAmt !== origAmt ||
    (String(row._edit_so_hd || '').trim() !== '' &&
      String(row._edit_thanhtoan || 'Chuyển khoản') !== String(row.thanhtoan || 'Chuyển khoản'))
  )
}

function onInvoiceNoChange(row) {
  if (String(row._edit_so_hd || '').trim() !== '') {
    if (!row._edit_ngay_hd) {
      row._edit_ngay_hd = todayYmd()
    }
    if (row._edit_so_tien_da_thu === null || row._edit_so_tien_da_thu === undefined || row._edit_so_tien_da_thu === '') {
      row._edit_so_tien_da_thu = Number(row.tong_sau_vat || 0)
    }
  }
  row._dirty = isRowModified(row)
}

function onRowFieldChange(row) {
  row._dirty = isRowModified(row)
}

function paymentCompareInfo(row) {
  const target = Math.round(Number(row.tong_sau_vat || 0))
  const paidRaw = row._edit_so_tien_da_thu
  if (paidRaw === null || paidRaw === undefined || paidRaw === '') {
    return null
  }
  const paid = Math.round(Number(paidRaw || 0))
  const diff = target - paid
  if (diff > 0) {
    return { label: `Thiếu ${formatMoney(diff)} đ`, severity: 'danger' }
  }
  if (diff < 0) {
    return { label: `Dư ${formatMoney(Math.abs(diff))} đ`, severity: 'info' }
  }
  return { label: 'Thu đủ', severity: 'success' }
}

const dirtyRows = computed(() => items.value.filter((r) => r._dirty))

function resetEdits() {
  for (const row of items.value) {
    row._edit_so_hd = row.so_hoa_don || ''
    row._edit_ngay_hd = row.ngay_hoa_don || ''
    row._edit_thanhtoan = row.thanhtoan || 'Chuyển khoản'
    row._edit_so_tien_da_thu =
      row.so_tien_da_thu !== null && row.so_tien_da_thu !== undefined ? Number(row.so_tien_da_thu) : null
    row._dirty = false
  }
}

async function loadInvoices() {
  loading.value = true
  try {
    const { data, meta } = await http.get('/invoices', {
      withMeta: true,
      params: { ...filters },
    })
    items.value = hydrateRows(data?.items || [])
    totalRecords.value = meta?.total ?? items.value.length
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tải danh sách TBP', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

function setPaidTab(val) {
  filters.paid = val
  filters.page = 1
  loadInvoices()
}

function searchNow() {
  filters.page = 1
  loadInvoices()
}

function onPage(ev) {
  filters.page = (ev.page ?? 0) + 1
  filters.per_page = ev.rows ?? 30
  loadInvoices()
}

async function saveAllModified() {
  const modified = dirtyRows.value
  if (modified.length === 0) {
    toast.add({ severity: 'warn', summary: 'Chưa có thay đổi', detail: 'Nhập Số hóa đơn và Ngày hóa đơn trên lưới rồi bấm Lưu.', life: 3500 })
    return
  }

  const entries = []
  for (const row of modified) {
    const soHd = String(row._edit_so_hd || '').trim()
    const ngayHd = String(row._edit_ngay_hd || '').trim()
    if (!soHd || !ngayHd) {
      toast.add({
        severity: 'warn',
        summary: 'Thiếu thông tin hóa đơn',
        detail: `TBP ${row.so_thong_bao_nop_tien || row.so_ho_so}: vui lòng nhập đủ Số hóa đơn và Ngày hóa đơn.`,
        life: 4500,
      })
      return
    }
    entries.push({
      id: row.id,
      so_hoa_don: soHd,
      ngay_hoa_don: ngayHd,
      thanhtoan: row._edit_thanhtoan || 'Chuyển khoản',
      so_tien_da_thu:
        row._edit_so_tien_da_thu !== null && row._edit_so_tien_da_thu !== undefined && row._edit_so_tien_da_thu !== ''
          ? Number(row._edit_so_tien_da_thu)
          : null,
    })
  }

  savingAll.value = true
  try {
    const res = await http.post('/invoices/confirm-paid', { entries })
    toast.add({ severity: 'success', summary: 'Đã lưu & xác nhận nộp phí', detail: res.message, life: 4500 })
    await loadInvoices()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu hóa đơn', detail: err.message, life: 4500 })
  } finally {
    savingAll.value = false
  }
}

async function downloadTbp(row) {
  if (!row.batch_id) return
  try {
    await http.download(`/batches/${row.batch_id}/fee-notice/export`, {}, `TBP_${row.id}.docx`)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được TBP', detail: err.message, life: 4000 })
  }
}

onMounted(() => loadInvoices())
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Hóa đơn VAT &amp; Xác nhận Nộp phí</h1>
        <p class="text-slate-500 mt-0.5">
          Nhập trực tiếp Số hóa đơn, Ngày hóa đơn và Hình thức thanh toán cho từng dòng ngay trên lưới rồi bấm Lưu để xác nhận Đã nộp phí đồng loạt.
        </p>
      </div>
      <div class="flex items-center gap-2">
        <Button
          v-if="dirtyRows.length > 0"
          label="Hủy sửa"
          icon="pi pi-undo"
          severity="secondary"
          outlined
          size="small"
          @click="resetEdits"
        />
        <Button
          v-permission="'invoice.confirm_paid'"
          :label="dirtyRows.length > 0 ? `Lưu & Xác nhận nộp phí (${dirtyRows.length} dòng)` : 'Lưu & Xác nhận nộp phí'"
          icon="pi pi-save"
          severity="success"
          size="small"
          :loading="savingAll"
          :disabled="dirtyRows.length === 0"
          @click="saveAllModified"
        />
        <Button icon="pi pi-refresh" severity="secondary" outlined size="small" :loading="loading" @click="loadInvoices" />
      </div>
    </div>

    <div class="bg-white border border-slate-200 rounded-lg p-3 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div class="flex flex-wrap items-center gap-1.5">
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.paid === 'unpaid' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setPaidTab('unpaid')"
          >
            Chờ nộp phí / Chưa xuất HĐ
          </button>
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.paid === 'paid' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setPaidTab('paid')"
          >
            Đã nộp phí / Đã xuất HĐ
          </button>
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.paid === 'partial' ? 'bg-rose-600 text-white border-rose-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setPaidTab('partial')"
          >
            Thu chưa đủ
          </button>
          <button
            type="button"
            class="px-3 py-1.5 rounded border cursor-pointer"
            :class="filters.paid === 'all' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-700 border-slate-200'"
            @click="setPaidTab('all')"
          >
            Tất cả TBP chính thức
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <Select v-model="filters.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-40" @change="searchNow" />
          <InputText v-model="filters.year" placeholder="Năm (VD: 2027)" class="w-32" @keyup.enter="searchNow" />
          <InputText v-model="filters.q" placeholder="Số TBP, HĐ, HS, DN, MST..." class="w-60" @keyup.enter="searchNow" />
          <Button label="Lọc" icon="pi pi-search" size="small" @click="searchNow" />
        </div>
      </div>

      <DataTable
        :value="items"
        :loading="loading"
        data-key="id"
        lazy
        paginator
        :rows="filters.per_page"
        :total-records="totalRecords"
        :rows-per-page-options="[20, 30, 50, 100]"
        striped-rows
        size="small"
        responsive-layout="scroll"
        :row-class="(row) => (row._dirty ? '!bg-emerald-50/70' : '')"
        @page="onPage"
      >
        <template #empty>
          <div class="text-center py-8 text-slate-500">Không có Thông báo phí nào phù hợp.</div>
        </template>
        <Column header="Số TBP & Hồ sơ" style="min-width: 170px">
          <template #body="{ data }">
            <div class="text-slate-900">{{ data.so_thong_bao_nop_tien }}</div>
            <button
              type="button"
              class="text-sky-700 hover:underline text-left cursor-pointer"
              @click="router.push({ name: 'dossier-detail', params: { id: data.dossier_id } })"
            >
              HS: {{ data.so_ho_so }}
            </button>
            <div class="text-slate-500">Ngày TBP: {{ data.ngay_tbp || '-' }} · Miền {{ data.ma_i }}</div>
          </template>
        </Column>
        <Column header="Đơn vị nộp phí & MST" style="min-width: 200px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-2">{{ data.ten_don_vi_bao_phi || data.don_vi_de_nghi_cnhq_vn }}</div>
            <div class="text-slate-500">MST: {{ data.ma_so_dn_bao_phi || data.ma_so_dn || '-' }}</div>
            <div v-if="data.hinhthuc_combo && data.hinhthuc_combo !== 'Không Combo'" class="text-xs text-amber-700 mt-0.5">
              {{ data.hinhthuc_combo }}
              <span v-if="data.combo_dg !== null && data.combo_dg !== undefined"> · Đã thu Combo: {{ formatMoney(data.combo_dg) }} đ</span>
              <span v-if="data.combo_hd"> ({{ data.combo_hd }})</span>
            </div>
          </template>
        </Column>
        <Column header="Tổng TBP sau VAT" style="min-width: 140px">
          <template #body="{ data }">
            <div class="font-medium text-slate-900">{{ formatMoney(data.tong_sau_vat) }} đ</div>
            <div class="text-slate-500">Trước VAT: {{ formatMoney(data.tong_truoc_vat) }} đ</div>
          </template>
        </Column>
        <Column header="Số tiền đã thu (VNĐ)" style="min-width: 175px">
          <template #body="{ data }">
            <InputNumber
              v-model="data._edit_so_tien_da_thu"
              :min="0"
              :disabled="!canEditInvoices"
              placeholder="Nhập số tiền..."
              fluid
              @update:model-value="onRowFieldChange(data)"
            />
            <div v-if="paymentCompareInfo(data)" class="mt-1">
              <Tag :value="paymentCompareInfo(data).label" :severity="paymentCompareInfo(data).severity" />
            </div>
          </template>
        </Column>
        <Column header="Số hóa đơn VAT" style="min-width: 155px">
          <template #body="{ data }">
            <InputText
              v-model="data._edit_so_hd"
              :disabled="!canEditInvoices"
              placeholder="Nhập số HĐ..."
              class="w-full"
              @update:model-value="onInvoiceNoChange(data)"
            />
          </template>
        </Column>
        <Column header="Ngày hóa đơn" style="min-width: 150px">
          <template #body="{ data }">
            <InputText
              v-model="data._edit_ngay_hd"
              type="date"
              :disabled="!canEditInvoices"
              class="w-full"
              @update:model-value="onRowFieldChange(data)"
            />
          </template>
        </Column>
        <Column header="Hình thức TT" style="min-width: 155px">
          <template #body="{ data }">
            <Select
              v-model="data._edit_thanhtoan"
              :options="payMethods"
              :disabled="!canEditInvoices"
              class="w-full"
              @change="onRowFieldChange(data)"
            />
          </template>
        </Column>
        <Column header="Trạng thái" style="min-width: 135px">
          <template #body="{ data }">
            <div class="flex items-center gap-1.5">
              <Tag
                :value="data.so_hoa_don ? (data.batch_status || 'Đã nộp phí') : (data.batch_status || 'Chờ nộp phí')"
                :severity="data.so_hoa_don ? 'success' : 'warn'"
              />
              <Button
                v-if="data.batch_id"
                icon="pi pi-file-word"
                severity="info"
                text
                rounded
                size="small"
                title="Tải Word TBP"
                @click="downloadTbp(data)"
              />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>
  </div>
</template>
