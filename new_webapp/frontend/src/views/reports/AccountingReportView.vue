<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const router = useRouter()
const toast = useToast()

const currentYear = new Date().getFullYear()
const loading = ref(false)
const exporting = ref('')
const summary = ref(null)

const filters = reactive({
  year: currentYear,
  month: 0,
  ma_i: '',
  pcn_from: new Date().toISOString().slice(0, 10),
  pcn_to: new Date().toISOString().slice(0, 10),
})

const yearOptions = ref([currentYear, currentYear - 1, currentYear - 2])
const monthOptions = [
  { label: 'Cả năm', value: 0 },
  ...Array.from({ length: 12 }, (_, i) => ({ label: `Tháng ${i + 1}`, value: i + 1 })),
]
const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
  { label: 'Khác (Q)', value: 'Q' },
]

function formatMoney(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}

async function loadSummary() {
  loading.value = true
  try {
    const data = await http.get('/reports/accounting/summary', {
      params: { year: filters.year, ma_i: filters.ma_i },
    })
    summary.value = data
    if (Array.isArray(data.years) && data.years.length > 0) {
      const merged = Array.from(new Set([currentYear, ...data.years])).sort((a, b) => b - a)
      yearOptions.value = merged
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được báo cáo kế toán', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

async function exportInvoices() {
  exporting.value = 'invoices'
  try {
    const fname = await http.download(
      '/reports/accounting/invoices-excel',
      { year: filters.year, month: filters.month || '' },
      `BangKe_HoaDon_${filters.year}.xlsx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất Bảng kê hóa đơn', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất Excel', detail: err.message, life: 4500 })
  } finally {
    exporting.value = ''
  }
}

async function exportFeeTracking() {
  exporting.value = 'tracking'
  try {
    const fname = await http.download(
      '/reports/accounting/fee-tracking-excel',
      { year: filters.year },
      `TheoDoi_ThuPhi_${filters.year}.xlsx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất Theo dõi thu phí', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất Excel', detail: err.message, life: 4500 })
  } finally {
    exporting.value = ''
  }
}

async function exportPcn() {
  exporting.value = 'pcn'
  try {
    const fname = await http.download(
      '/reports/export-pcn',
      { from_date: filters.pcn_from, to_date: filters.pcn_to, ma_i: filters.ma_i },
      `DS_TiepNhan_PCN_${filters.pcn_from}.xlsx`,
    )
    toast.add({ severity: 'success', summary: 'Đã xuất danh sách sang PCN', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất Excel PCN', detail: err.message, life: 4500 })
  } finally {
    exporting.value = ''
  }
}

onMounted(() => loadSummary())
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Báo cáo Kế toán & Doanh thu</h1>
        <p class="text-slate-500 mt-0.5">
          Tổng hợp chính xác theo từng Thông báo nộp tiền chính thức (không nhân bản doanh thu theo số sản phẩm), xuất Bảng kê Hóa đơn & Theo dõi thu phí.
        </p>
      </div>
      <div class="flex flex-wrap items-center gap-2">
        <Select v-model="filters.year" :options="yearOptions" class="w-28" @change="loadSummary" />
        <Select v-model="filters.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-40" @change="loadSummary" />
        <Button icon="pi pi-refresh" severity="secondary" outlined size="small" :loading="loading" @click="loadSummary" />
      </div>
    </div>

    <!-- KPI Cards -->
    <div v-if="summary?.totals" class="grid grid-cols-1 md:grid-cols-4 gap-3">
      <div class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-1">
        <h4 class="text-slate-600">Tổng số TBP chính thức ({{ filters.year }})</h4>
        <div class="text-slate-900">{{ summary.totals.total_notices || 0 }} TBP</div>
        <div class="text-slate-500">Đã nộp: {{ summary.totals.paid_count || 0 }} | Chưa nộp: {{ summary.totals.unpaid_count || 0 }}</div>
      </div>
      <div class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-1">
        <h4 class="text-slate-600">Tổng doanh thu sau VAT</h4>
        <div class="text-sky-700">{{ formatMoney(summary.totals.total_after_vat) }} đ</div>
        <div class="text-slate-500">Trước VAT: {{ formatMoney(summary.totals.total_subtotal) }} đ</div>
      </div>
      <div class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-1">
        <h4 class="text-slate-600">Đã thu / Đã xuất Hóa đơn</h4>
        <div class="text-emerald-700">{{ formatMoney(summary.totals.paid_amount) }} đ</div>
        <div class="text-slate-500">Tiền VAT năm: {{ formatMoney(summary.totals.total_vat) }} đ</div>
      </div>
      <div class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-1">
        <h4 class="text-slate-600">Còn phải thu (Chưa xuất HĐ)</h4>
        <div class="text-amber-700">{{ formatMoney(summary.totals.unpaid_amount) }} đ</div>
        <div class="text-slate-500">{{ summary.totals.unpaid_count || 0 }} thông báo phí</div>
      </div>
    </div>

    <!-- Export Toolbar -->
    <div class="bg-white border border-slate-200 rounded-lg p-3.5 flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2">
        <Select v-model="filters.month" :options="monthOptions" option-label="label" option-value="value" class="w-32" />
        <Button
          label="Xuất Bảng kê Hóa đơn (.xlsx)"
          icon="pi pi-file-excel"
          severity="success"
          size="small"
          :loading="exporting === 'invoices'"
          @click="exportInvoices"
        />
        <Button
          label="Xuất Theo dõi Thu phí năm (.xlsx)"
          icon="pi pi-file-excel"
          severity="info"
          outlined
          size="small"
          :loading="exporting === 'tracking'"
          @click="exportFeeTracking"
        />
      </div>

      <div v-permission="'report.export_pcn'" class="flex flex-wrap items-center gap-2">
        <span class="text-slate-600">Chuyển PCN:</span>
        <InputText v-model="filters.pcn_from" type="date" class="w-36" />
        <InputText v-model="filters.pcn_to" type="date" class="w-36" />
        <Button
          label="Xuất DS sang PCN"
          icon="pi pi-file-excel"
          severity="secondary"
          outlined
          size="small"
          :loading="exporting === 'pcn'"
          @click="exportPcn"
        />
      </div>
    </div>

    <!-- Breakdown Tables -->
    <div class="grid grid-cols-1 lg:grid-cols-12 gap-4">
      <div class="lg:col-span-8 bg-white border border-slate-200 rounded-lg p-3 space-y-2">
        <h3 class="text-slate-800">Doanh thu theo Tháng ({{ filters.year }})</h3>
        <DataTable :value="summary?.by_month || []" :loading="loading" size="small" striped-rows responsive-layout="scroll">
          <template #empty>
            <div class="text-center py-6 text-slate-500">Không có dữ liệu doanh thu trong năm {{ filters.year }}.</div>
          </template>
          <Column header="Tháng">
            <template #body="{ data }">Tháng {{ data.thang }}</template>
          </Column>
          <Column header="Số TBP" field="notice_count" />
          <Column header="Đã nộp" field="paid_count" />
          <Column header="Trước VAT">
            <template #body="{ data }">{{ formatMoney(data.subtotal) }} đ</template>
          </Column>
          <Column header="VAT">
            <template #body="{ data }">{{ formatMoney(data.vat_amount) }} đ</template>
          </Column>
          <Column header="Tổng sau VAT">
            <template #body="{ data }">{{ formatMoney(data.total_after_vat) }} đ</template>
          </Column>
          <Column header="Đã thu">
            <template #body="{ data }">{{ formatMoney(data.paid_amount) }} đ</template>
          </Column>
        </DataTable>
      </div>

      <div class="lg:col-span-4 bg-white border border-slate-200 rounded-lg p-3 space-y-2">
        <h3 class="text-slate-800">Tổng hợp theo Miền</h3>
        <DataTable :value="summary?.by_region || []" :loading="loading" size="small" striped-rows>
          <Column header="Miền">
            <template #body="{ data }">Miền {{ data.ma_i }}</template>
          </Column>
          <Column header="TBP" field="notice_count" />
          <Column header="Tổng sau VAT">
            <template #body="{ data }">{{ formatMoney(data.total_after_vat) }} đ</template>
          </Column>
          <Column header="Đã thu">
            <template #body="{ data }">{{ formatMoney(data.paid_amount) }} đ</template>
          </Column>
        </DataTable>
      </div>
    </div>

    <!-- Doanh thu Hợp đồng Combo (tách riêng với Thông báo phí) -->
    <div v-if="summary?.combo_summary" class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
        <div>
          <h3 class="text-slate-800">Doanh thu Hợp đồng Combo tách riêng ({{ filters.year }})</h3>
          <p class="text-xs text-slate-500">
            Theo dõi độc lập các khoản thu trước theo hợp đồng Combo toàn phần và Combo 1 phần, không cộng trùng vào doanh thu TBP.
          </p>
        </div>
        <div class="flex flex-wrap items-center gap-3 text-sm">
          <div class="px-3 py-1 rounded bg-sky-50 border border-sky-200 text-sky-900">
            Tổng thu Combo ({{ summary.combo_summary.combo_count }} HS):
            <strong class="ml-1">{{ formatMoney(summary.combo_summary.combo_total) }} đ</strong>
          </div>
          <div class="px-3 py-1 rounded bg-amber-50 border border-amber-200 text-amber-900">
            Combo toàn phần ({{ summary.combo_summary.full_count }} HS):
            <strong class="ml-1">{{ formatMoney(summary.combo_summary.full_total) }} đ</strong>
          </div>
          <div class="px-3 py-1 rounded bg-slate-50 border border-slate-200 text-slate-800">
            Combo 1 phần ({{ summary.combo_summary.partial_count }} HS):
            <strong class="ml-1">{{ formatMoney(summary.combo_summary.partial_total) }} đ</strong>
          </div>
        </div>
      </div>

      <DataTable :value="summary.combo_summary.items || []" :loading="loading" size="small" striped-rows responsive-layout="scroll">
        <template #empty>
          <div class="text-center py-5 text-slate-400">Chưa có hồ sơ Combo nào trong năm {{ filters.year }}.</div>
        </template>
        <Column header="Số hồ sơ" style="width: 150px">
          <template #body="{ data }">
            <button type="button" class="text-sky-700 hover:underline cursor-pointer" @click="router.push({ name: 'dossier-detail', params: { id: data.id } })">
              {{ data.so_ho_so }}
            </button>
          </template>
        </Column>
        <Column field="don_vi_de_nghi_cnhq_vn" header="Doanh nghiệp" />
        <Column header="Hình thức" style="width: 145px">
          <template #body="{ data }">
            <Tag :value="data.hinhthuc_combo" :severity="data.hinhthuc_combo === 'Combo toàn phần' ? 'warn' : 'info'" />
          </template>
        </Column>
        <Column field="combo_hd" header="Số hợp đồng" style="width: 150px" />
        <Column header="Số tiền đã thu" style="width: 150px">
          <template #body="{ data }">
            <span class="font-medium text-emerald-700">{{ formatMoney(data.combo_dg) }} đ</span>
          </template>
        </Column>
        <Column field="combo_so_hoa_don" header="Số hóa đơn" style="width: 130px" />
        <Column field="combo_ngay_thu" header="Ngày thu" style="width: 120px" />
      </DataTable>
    </div>
  </div>
</template>
