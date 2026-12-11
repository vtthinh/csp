<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const router = useRouter()
const toast = useToast()

const loading = ref(false)
const exporting = ref(false)
const items = ref([])
const totalRecords = ref(0)
const qcvnOptions = ref([])

const filters = reactive({
  so_ho_so: '',
  so_gcn: '',
  don_vi: '',
  ten_san_pham: '',
  ky_hieu: '',
  ma_hs: '',
  qcvn: '',
  pt: '',
  ma_i: '',
  trang_thai: '',
  from_date: '',
  to_date: '',
  gcn_only: false,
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

const ptOptions = [
  { label: 'Tất cả PT', value: '' },
  { label: 'Phương thức 3', value: '3' },
  { label: 'Phương thức 7', value: '7' },
]

const statusOptions = [
  { label: 'Tất cả trạng thái', value: '' },
  { label: 'Đăng ký mới', value: 'Đăng ký mới' },
  { label: 'Chờ phân công', value: 'Chờ phân công' },
  { label: 'Chờ xử lý', value: 'Chờ xử lý' },
  { label: 'Đang xử lý', value: 'Đang xử lý' },
  { label: 'Chờ thẩm định NB', value: 'Chờ thẩm định NB' },
  { label: 'Chờ phê duyệt NB', value: 'Chờ phê duyệt NB' },
  { label: 'Chờ thẩm định tập trung', value: 'Chờ thẩm định tập trung' },
  { label: 'Cấp GCN, cấp TBP', value: 'Cấp GCN, cấp TBP' },
  { label: 'Cấp GCN, không cấp TBP', value: 'Cấp GCN, không cấp TBP' },
  { label: 'Không cấp GCN, cấp TBP', value: 'Không cấp GCN, cấp TBP' },
  { label: 'Không cấp GCN, không cấp TBP', value: 'Không cấp GCN, không cấp TBP' },
  { label: 'Chờ nộp phí', value: 'Chờ nộp phí' },
  { label: 'Đã nộp phí', value: 'Đã nộp phí' },
  { label: 'Đã trả GCN', value: 'Đã trả GCN' },
  { label: 'Hoàn thành', value: 'Hoàn thành' },
  { label: 'Chờ phê duyệt dừng xử lý', value: 'Chờ phê duyệt dừng xử lý' },
  { label: 'Dừng xử lý', value: 'Dừng xử lý' },
  { label: 'Chờ phê duyệt tiếp tục xử lý', value: 'Chờ phê duyệt tiếp tục xử lý' },
]

function buildParams() {
  return {
    so_ho_so: filters.so_ho_so,
    so_gcn: filters.so_gcn,
    don_vi: filters.don_vi,
    ten_san_pham: filters.ten_san_pham,
    ky_hieu: filters.ky_hieu,
    ma_hs: filters.ma_hs,
    qcvn: filters.qcvn,
    pt: filters.pt,
    ma_i: filters.ma_i,
    trang_thai: filters.trang_thai,
    from_date: filters.from_date,
    to_date: filters.to_date,
    gcn_only: filters.gcn_only ? '1' : '',
    page: filters.page,
    per_page: filters.per_page,
  }
}

async function runSearch() {
  loading.value = true
  try {
    const { data, meta } = await http.get('/search/dossiers', {
      withMeta: true,
      params: buildParams(),
    })
    items.value = data?.items || []
    totalRecords.value = meta?.total ?? items.value.length
    if (qcvnOptions.value.length === 0 && Array.isArray(data?.qcvn_options)) {
      qcvnOptions.value = [
        { label: 'Tất cả QCVN', value: '' },
        ...data.qcvn_options.map((q) => ({ label: q, value: q })),
      ]
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tra cứu', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

function searchNow() {
  filters.page = 1
  runSearch()
}

function resetFilters() {
  Object.assign(filters, {
    so_ho_so: '',
    so_gcn: '',
    don_vi: '',
    ten_san_pham: '',
    ky_hieu: '',
    ma_hs: '',
    qcvn: '',
    pt: '',
    ma_i: '',
    trang_thai: '',
    from_date: '',
    to_date: '',
    gcn_only: false,
    page: 1,
  })
  runSearch()
}

function onPage(event) {
  filters.page = (event.page ?? 0) + 1
  filters.per_page = event.rows ?? 30
  runSearch()
}

async function export55Fields() {
  exporting.value = true
  try {
    const params = buildParams()
    delete params.page
    delete params.per_page
    const fname = await http.download('/search/dossiers/export-55', params, 'CNHQ_TraCuu_55Truong.xlsx')
    toast.add({ severity: 'success', summary: 'Đã xuất Excel 55 trường', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất Excel', detail: err.message, life: 4500 })
  } finally {
    exporting.value = false
  }
}

onMounted(() => {
  runSearch()
})
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Tra cứu Hồ sơ nâng cao & Xuất Excel 55 trường</h1>
        <p class="text-slate-500 mt-0.5">
          Lọc chính xác theo bảng chuẩn hóa QCVN 1-N, tôn trọng phạm vi dữ liệu được phân quyền và xuất báo cáo chuẩn .xlsx theo đúng bộ lọc hiện tại.
        </p>
      </div>
      <div class="flex items-center gap-2">
        <Button
          v-permission="'search.export_55'"
          label="Xuất Excel 55 trường (.xlsx)"
          icon="pi pi-file-excel"
          severity="success"
          size="small"
          :loading="exporting"
          @click="export55Fields"
        />
      </div>
    </div>

    <!-- Filter Form -->
    <div class="bg-white border border-slate-200 rounded-lg p-3.5 space-y-3">
      <div class="grid grid-cols-1 md:grid-cols-4 gap-2.5">
        <div class="space-y-1">
          <label class="block text-slate-600">Số hồ sơ</label>
          <InputText v-model="filters.so_ho_so" placeholder="VD: 2026/..." class="w-full" @keyup.enter="searchNow" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Số GCN</label>
          <InputText v-model="filters.so_gcn" placeholder="Số giấy chứng nhận..." class="w-full" @keyup.enter="searchNow" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Doanh nghiệp / MST</label>
          <InputText v-model="filters.don_vi" placeholder="Tên DN hoặc MST..." class="w-full" @keyup.enter="searchNow" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Ký hiệu sản phẩm</label>
          <InputText v-model="filters.ky_hieu" placeholder="Model / Ký hiệu..." class="w-full" @keyup.enter="searchNow" />
        </div>

        <div class="space-y-1">
          <label class="block text-slate-600">Tên sản phẩm</label>
          <InputText v-model="filters.ten_san_pham" placeholder="Tên sản phẩm..." class="w-full" @keyup.enter="searchNow" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Mã HS</label>
          <InputText v-model="filters.ma_hs" placeholder="VD: 8517.62.59" class="w-full" @keyup.enter="searchNow" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Quy chuẩn kỹ thuật (QCVN)</label>
          <Select
            v-model="filters.qcvn"
            :options="qcvnOptions"
            option-label="label"
            option-value="value"
            filter
            placeholder="Tất cả QCVN"
            class="w-full"
          />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Trạng thái</label>
          <Select
            v-model="filters.trang_thai"
            :options="statusOptions"
            option-label="label"
            option-value="value"
            class="w-full"
          />
        </div>

        <div class="space-y-1">
          <label class="block text-slate-600">Phương thức</label>
          <Select v-model="filters.pt" :options="ptOptions" option-label="label" option-value="value" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Miền</label>
          <Select v-model="filters.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Từ ngày ({{ filters.gcn_only ? 'Cấp GCN' : 'Đăng ký' }})</label>
          <InputText v-model="filters.from_date" type="date" class="w-full" />
        </div>
        <div class="space-y-1">
          <label class="block text-slate-600">Đến ngày ({{ filters.gcn_only ? 'Cấp GCN' : 'Đăng ký' }})</label>
          <InputText v-model="filters.to_date" type="date" class="w-full" />
        </div>
      </div>

      <div class="flex flex-wrap items-center justify-between gap-2 pt-1 border-t border-slate-100">
        <label class="flex items-center gap-2 text-slate-700 cursor-pointer">
          <Checkbox v-model="filters.gcn_only" :binary="true" @change="searchNow" />
          <span>Chỉ tra cứu các sản phẩm đã cấp số GCN chính thức</span>
        </label>
        <div class="flex items-center gap-2">
          <span class="text-slate-500">Tìm thấy {{ totalRecords }} dòng sản phẩm</span>
          <Button label="Đặt lại" severity="secondary" text size="small" @click="resetFilters" />
          <Button label="Tra cứu" icon="pi pi-search" size="small" :loading="loading" @click="searchNow" />
        </div>
      </div>
    </div>

    <!-- Results Table -->
    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <DataTable
        :value="items"
        :loading="loading"
        lazy
        paginator
        :rows="filters.per_page"
        :total-records="totalRecords"
        :rows-per-page-options="[20, 30, 50, 100]"
        striped-rows
        size="small"
        responsive-layout="scroll"
        @page="onPage"
      >
        <template #empty>
          <div class="text-center py-8 text-slate-500">Không tìm thấy dòng sản phẩm nào khớp điều kiện tra cứu.</div>
        </template>

        <Column header="Số hồ sơ" style="min-width: 145px">
          <template #body="{ data }">
            <button
              type="button"
              class="text-sky-700 hover:underline text-left cursor-pointer"
              @click="router.push({ name: 'dossier-detail', params: { id: data.dossier_id } })"
            >
              {{ data.so_ho_so }}
            </button>
            <div class="text-slate-500">{{ data.ngay_dang_ky || '-' }} · Miền {{ data.ma_i }}</div>
          </template>
        </Column>

        <Column header="Doanh nghiệp & MST" style="min-width: 210px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-2">{{ data.don_vi_de_nghi_cnhq_vn }}</div>
            <div class="text-slate-500">MST: {{ data.ma_so_dn || '-' }}</div>
          </template>
        </Column>

        <Column header="Sản phẩm & Ký hiệu" style="min-width: 220px">
          <template #body="{ data }">
            <div class="text-slate-800">{{ data.ten_san_pham_vn }}</div>
            <div class="text-slate-500">
              {{ data.ky_hieu }} <span v-if="data.nhanhieu">({{ data.nhanhieu }})</span>
            </div>
            <div v-if="data.ma_hs" class="text-slate-500">HS: {{ data.ma_hs }}</div>
          </template>
        </Column>

        <Column header="PT / QCVN" style="min-width: 180px">
          <template #body="{ data }">
            <div>PT{{ data.phuong_thuc_chung_nhan }} · {{ data.nguon_goc_nhap_khau_sxtn || '-' }}</div>
            <div class="text-slate-500 line-clamp-2">{{ data.quy_chuan_ky_thuat || '-' }}</div>
          </template>
        </Column>

        <Column header="Số GCN & Hiệu lực" style="min-width: 170px">
          <template #body="{ data }">
            <div v-if="data.so_gcn">
              <Tag
                :value="data.so_gcn"
                :severity="Number(data.is_temp_gcn) === 0 ? 'success' : 'secondary'"
              />
            </div>
            <div v-if="data.ngay_cap_gcn" class="text-slate-500 mt-0.5">
              Cấp: {{ data.ngay_cap_gcn }}
              <span v-if="data.ngay_het_han_gcn">→ {{ data.ngay_het_han_gcn }}</span>
            </div>
            <div v-if="data.so_thong_bao_nop_tien" class="text-slate-500">
              TBP: {{ data.so_thong_bao_nop_tien }}
            </div>
          </template>
        </Column>

        <Column header="Trạng thái & NXL" style="min-width: 145px">
          <template #body="{ data }">
            <Tag :value="data.trang_thai || '-'" severity="info" />
            <div class="text-slate-500 mt-0.5">{{ data.nguoi_xu_ly || '-' }}</div>
          </template>
        </Column>
      </DataTable>
    </div>
  </div>
</template>
