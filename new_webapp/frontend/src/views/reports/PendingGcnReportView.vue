<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const router = useRouter()
const toast = useToast()

const activeTab = ref('0')
const loadingPending = ref(false)
const exportingPending = ref(false)
const pendingItems = ref([])
const pendingSummary = ref({ total_pending: 0, overdue_over_7_days: 0, by_region: {} })

const filters = reactive({
  ma_i: '',
  over_7_only: false,
})

const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
  { label: 'Khác (Q)', value: 'Q' },
]

// Sequence Gaps
const currentYear = new Date().getFullYear()
const gapYear = ref(currentYear)
const gapYearOptions = [currentYear, currentYear - 1, currentYear - 2, currentYear - 3]
const loadingGaps = ref(false)
const gapsData = ref(null)

async function loadPending() {
  loadingPending.value = true
  try {
    const data = await http.get('/reports/pending-gcn', {
      params: {
        ma_i: filters.ma_i,
        overdue_days: filters.over_7_only ? 7 : 0,
      },
    })
    pendingItems.value = data.items || []
    pendingSummary.value = data.summary || { total_pending: 0, overdue_over_7_days: 0, by_region: {} }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được báo cáo HS chưa cấp GCN', detail: err.message, life: 4500 })
  } finally {
    loadingPending.value = false
  }
}

async function exportPending3Sheets() {
  exportingPending.value = true
  try {
    const fname = await http.download('/reports/pending-gcn/export', {}, 'BaoCao_HS_ChuaCapGCN_3Mien.xlsx')
    toast.add({ severity: 'success', summary: 'Đã xuất Excel 3 miền', detail: fname, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi xuất Excel', detail: err.message, life: 4500 })
  } finally {
    exportingPending.value = false
  }
}

async function loadGaps() {
  loadingGaps.value = true
  try {
    gapsData.value = await http.get('/reports/sequence-gaps', {
      params: { year: gapYear.value },
    })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được kiểm tra lủng số', detail: err.message, life: 4500 })
  } finally {
    loadingGaps.value = false
  }
}

onMounted(() => {
  loadPending()
  loadGaps()
})
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Báo cáo Hồ sơ chưa cấp GCN & Cảnh báo Lủng số</h1>
        <p class="text-slate-500 mt-0.5">
          Theo dõi đầy đủ hồ sơ chưa cấp GCN chính thức (PT3 &amp; PT7), cảnh báo chậm &gt; 7 ngày và kiểm tra lủng số GCN/TBP chung toàn Trung tâm.
        </p>
      </div>
      <Button
        v-permission="'report.pending_gcn'"
        label="Xuất Excel 3 sheet MB/MN/MT (.xlsx)"
        icon="pi pi-file-excel"
        severity="success"
        size="small"
        :loading="exportingPending"
        @click="exportPending3Sheets"
      />
    </div>

    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <Tabs v-model:value="activeTab">
        <TabList>
          <Tab value="0">HS chưa cấp GCN ({{ pendingSummary.total_pending }})</Tab>
          <Tab value="1">
            Cảnh báo Lủng số GCN & TBP
            <span v-if="gapsData"> ({{ gapsData.total_gaps }})</span>
          </Tab>
        </TabList>

        <TabPanels>
          <!-- TAB 0: PENDING GCN -->
          <TabPanel value="0">
            <div class="space-y-3 pt-2">
              <div class="flex flex-wrap items-center justify-between gap-2 bg-slate-50 border border-slate-200 rounded p-2.5">
                <div class="flex flex-wrap items-center gap-3">
                  <span>Tổng chưa cấp: {{ pendingSummary.total_pending }}</span>
                  <Tag :value="`Chậm > 7 ngày: ${pendingSummary.overdue_over_7_days}`" severity="danger" />
                  <span>MB: {{ pendingSummary.by_region?.A || 0 }} · MN: {{ pendingSummary.by_region?.B || 0 }} · MT: {{ pendingSummary.by_region?.C || 0 }}</span>
                </div>
                <div class="flex flex-wrap items-center gap-2">
                  <Select v-model="filters.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-40" @change="loadPending" />
                  <label class="flex items-center gap-1.5 cursor-pointer">
                    <Checkbox v-model="filters.over_7_only" :binary="true" @change="loadPending" />
                    <span>Chỉ chậm &gt; 7 ngày</span>
                  </label>
                  <Button icon="pi pi-refresh" severity="secondary" outlined size="small" :loading="loadingPending" @click="loadPending" />
                </div>
              </div>

              <DataTable :value="pendingItems" :loading="loadingPending" paginator :rows="25" striped-rows size="small" responsive-layout="scroll">
                <template #empty>
                  <div class="text-center py-6 text-slate-500">Không có hồ sơ chưa cấp GCN phù hợp điều kiện lọc.</div>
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
                    <div class="text-slate-500">Miền {{ data.ma_i }} · ĐK: {{ data.ngay_dang_ky || '-' }}</div>
                  </template>
                </Column>
                <Column header="Số ngày chờ" style="width: 110px">
                  <template #body="{ data }">
                    <Tag :value="`${data.days_elapsed} ngày`" :severity="data.is_overdue_7 ? 'danger' : 'info'" />
                  </template>
                </Column>
                <Column header="Doanh nghiệp" field="don_vi_de_nghi_cnhq_vn" style="min-width: 210px" />
                <Column header="Sản phẩm & Ký hiệu" style="min-width: 210px">
                  <template #body="{ data }">
                    <div>{{ data.ten_san_pham_vn }}</div>
                    <div class="text-slate-500">{{ data.ky_hieu }} (PT{{ data.phuong_thuc_chung_nhan }})</div>
                  </template>
                </Column>
                <Column header="NXL / Hạn XL" style="min-width: 150px">
                  <template #body="{ data }">
                    <div>{{ data.nguoi_xu_ly || '-' }}</div>
                    <div class="text-slate-500">Hạn: {{ data.deadline || '-' }}</div>
                  </template>
                </Column>
                <Column header="Trạng thái" style="min-width: 140px">
                  <template #body="{ data }">
                    <Tag :value="data.trang_thai" severity="warn" />
                  </template>
                </Column>
              </DataTable>
            </div>
          </TabPanel>

          <!-- TAB 1: SEQUENCE GAPS -->
          <TabPanel value="1">
            <div class="space-y-4 pt-2">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="text-slate-600">
                  Kiểm tra tính liên tục của dãy số GCN (`ma_nnnn`) theo miền A/B/C/Q và dãy số TBP chính thức theo miền MB/MN/MT/TT.
                </div>
                <div class="flex items-center gap-2">
                  <Select v-model="gapYear" :options="gapYearOptions" class="w-28" @change="loadGaps" />
                  <Button label="Kiểm tra lại" icon="pi pi-search" size="small" :loading="loadingGaps" @click="loadGaps" />
                </div>
              </div>

              <Message v-if="gapsData && gapsData.total_gaps === 0" severity="success" :closable="false">
                Tuyệt vời! Trong năm {{ gapYear }} ({{ gapsData.mode === 'unified_center' ? 'Cấp số chung toàn Trung tâm' : 'Cấp số theo từng miền' }}) không phát hiện khoảng lủng số (gap &gt; 1) nào ở Số hồ sơ, GCN và Thông báo phí.
              </Message>

              <div class="grid grid-cols-1 xl:grid-cols-3 gap-4">
                <div class="border border-slate-200 rounded-lg p-3 space-y-2">
                  <h3 class="text-slate-800">Khoảng lủng Số hồ sơ ({{ gapsData?.dossier_gaps?.length || 0 }})</h3>
                  <DataTable :value="gapsData?.dossier_gaps || []" size="small" striped-rows>
                    <template #empty>
                      <div class="text-center py-4 text-slate-500">0 khoảng lủng số hồ sơ.</div>
                    </template>
                    <Column header="Nhóm" field="group" />
                    <Column header="Từ số thiếu" field="missing_from" />
                    <Column header="Đến số thiếu" field="missing_to" />
                    <Column header="Số lượng thiếu">
                      <template #body="{ data }">
                        <Tag :value="`${data.missing_count} số`" severity="danger" />
                      </template>
                    </Column>
                  </DataTable>
                </div>

                <div class="border border-slate-200 rounded-lg p-3 space-y-2">
                  <h3 class="text-slate-800">Khoảng lủng Số GCN ({{ gapsData?.gcn_gaps?.length || 0 }})</h3>
                  <DataTable :value="gapsData?.gcn_gaps || []" size="small" striped-rows>
                    <template #empty>
                      <div class="text-center py-4 text-slate-500">0 khoảng lủng số GCN.</div>
                    </template>
                    <Column header="Nhóm" field="group" />
                    <Column header="Từ số thiếu" field="missing_from" />
                    <Column header="Đến số thiếu" field="missing_to" />
                    <Column header="Số lượng thiếu">
                      <template #body="{ data }">
                        <Tag :value="`${data.missing_count} số`" severity="danger" />
                      </template>
                    </Column>
                  </DataTable>
                </div>

                <div class="border border-slate-200 rounded-lg p-3 space-y-2">
                  <h3 class="text-slate-800">Khoảng lủng Số TBP ({{ gapsData?.tbp_gaps?.length || 0 }})</h3>
                  <DataTable :value="gapsData?.tbp_gaps || []" size="small" striped-rows>
                    <template #empty>
                      <div class="text-center py-4 text-slate-500">0 khoảng lủng số TBP.</div>
                    </template>
                    <Column header="Nhóm" field="group" />
                    <Column header="Từ số thiếu" field="missing_from" />
                    <Column header="Đến số thiếu" field="missing_to" />
                    <Column header="Số lượng thiếu">
                      <template #body="{ data }">
                        <Tag :value="`${data.missing_count} số`" severity="danger" />
                      </template>
                    </Column>
                  </DataTable>
                </div>
              </div>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>
  </div>
</template>
