<script setup>
import { onMounted, ref } from 'vue'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'

const toast = useToast()
const confirm = useConfirm()

const activeTab = ref('0')
const loadingRec = ref(false)
const syncingCounters = ref(false)
const recData = ref(null)

const loadingTemplates = ref(false)
const templates = ref([])
const uploadingKey = ref('')

function formatMoney(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}

async function loadReconcile() {
  loadingRec.value = true
  try {
    recData.value = await http.get('/admin/cutover/reconcile')
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi đối soát', detail: err.message, life: 4500 })
  } finally {
    loadingRec.value = false
  }
}

async function syncCounters() {
  syncingCounters.value = true
  try {
    const res = await http.post('/admin/cutover/sync-counters', {})
    toast.add({ severity: 'success', summary: 'Đã đồng bộ bộ đếm', detail: res.message, life: 3500 })
    await loadReconcile()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi đồng bộ bộ đếm', detail: err.message, life: 4500 })
  } finally {
    syncingCounters.value = false
  }
}

async function loadTemplates() {
  loadingTemplates.value = true
  try {
    const data = await http.get('/admin/templates')
    templates.value = data.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tải danh sách biểu mẫu', detail: err.message, life: 4500 })
  } finally {
    loadingTemplates.value = false
  }
}

async function onUploadTemplate(key, event) {
  const file = event.target.files?.[0]
  if (!file) return
  uploadingKey.value = key
  try {
    const fd = new FormData()
    fd.append('file', file)
    const res = await http.post(`/admin/templates/${key}`, fd)
    toast.add({ severity: 'success', summary: 'Đã tải lên biểu mẫu', detail: res.message, life: 3500 })
    await loadTemplates()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Tải lên thất bại', detail: err.message, life: 4500 })
  } finally {
    uploadingKey.value = ''
    event.target.value = ''
  }
}

async function downloadTemplate(item) {
  try {
    await http.download(`/admin/templates/${item.key}`, {}, item.file)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tải file', detail: err.message, life: 4000 })
  }
}

function confirmDeleteTemplate(item) {
  confirm.require({
    message: `Gỡ file mẫu tùy chỉnh "${item.file}" để hệ thống quay về mẫu tích hợp sẵn?`,
    header: 'Xác nhận gỡ biểu mẫu',
    icon: 'pi pi-trash',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Gỡ file mẫu',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.delete(`/admin/templates/${item.key}`)
        toast.add({ severity: 'success', summary: 'Đã gỡ', detail: res.message, life: 3000 })
        await loadTemplates()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

onMounted(() => {
  loadReconcile()
  loadTemplates()
})
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Đối soát Dữ liệu, Bộ đếm & Biểu mẫu Word (UAT / Cutover)</h1>
        <p class="text-slate-500 mt-0.5">
          Đối chiếu số liệu dữ liệu cũ với hệ thống Web App mới, kiểm tra dữ liệu lệch chuẩn và quản lý file mẫu Word (.docx) thật.
        </p>
      </div>
      <Button
        icon="pi pi-refresh"
        label="Tải lại"
        severity="secondary"
        outlined
        size="small"
        :loading="loadingRec || loadingTemplates"
        @click="loadReconcile(); loadTemplates()"
      />
    </div>

    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <Tabs v-model:value="activeTab">
        <TabList>
          <Tab value="0">Đối soát Dữ liệu & Bộ đếm Cutover</Tab>
          <Tab value="1">Quản lý File mẫu Word (.docx)</Tab>
        </TabList>

        <TabPanels>
          <!-- TAB 0: RECONCILIATION -->
          <TabPanel value="0">
            <div v-if="recData" class="space-y-4 pt-2">
              <!-- Môi trường PHP -->
              <div class="flex flex-wrap items-center gap-2 bg-slate-50 border border-slate-200 rounded p-2.5">
                <span class="text-slate-600">PHP {{ recData.environment.php_version }}:</span>
                <Tag
                  v-for="(ok, ext) in recData.environment.extensions"
                  :key="ext"
                  :value="`${ext}: ${ok ? 'OK' : 'THIẾU'}`"
                  :severity="ok ? 'success' : 'danger'"
                />
                <Tag
                  :value="`storage/templates: ${recData.environment.templates_dir_writable ? 'Ghi OK' : 'Chưa có quyền ghi'}`"
                  :severity="recData.environment.templates_dir_writable ? 'success' : 'warn'"
                />
              </div>

              <!-- 4 Thẻ đối soát -->
              <div class="grid grid-cols-1 md:grid-cols-4 gap-3">
                <div class="border border-slate-200 rounded-lg p-3 space-y-1">
                  <div class="flex items-center justify-between">
                    <h4>Hồ sơ</h4>
                    <Tag :value="recData.reconciliation.dossiers.matched ? 'KHỚP 100%' : 'CHÊNH LỆCH'" :severity="recData.reconciliation.dossiers.matched ? 'success' : 'warn'" />
                  </div>
                  <div>Dữ liệu cũ: {{ recData.reconciliation.dossiers.source }}</div>
                  <div>Web App: {{ recData.reconciliation.dossiers.target }}</div>
                </div>

                <div class="border border-slate-200 rounded-lg p-3 space-y-1">
                  <div class="flex items-center justify-between">
                    <h4>Sản phẩm</h4>
                    <Tag :value="recData.reconciliation.products.matched ? 'KHỚP 100%' : 'CHÊNH LỆCH'" :severity="recData.reconciliation.products.matched ? 'success' : 'warn'" />
                  </div>
                  <div>Dữ liệu cũ: {{ recData.reconciliation.products.source }}</div>
                  <div>Web App: {{ recData.reconciliation.products.target }}</div>
                </div>

                <div class="border border-slate-200 rounded-lg p-3 space-y-1">
                  <div class="flex items-center justify-between">
                    <h4>GCN chính thức</h4>
                    <Tag :value="recData.reconciliation.official_gcn.matched ? 'KHỚP 100%' : 'CHÊNH LỆCH'" :severity="recData.reconciliation.official_gcn.matched ? 'success' : 'warn'" />
                  </div>
                  <div>Dữ liệu cũ: {{ recData.reconciliation.official_gcn.source }}</div>
                  <div>Web App: {{ recData.reconciliation.official_gcn.target }}</div>
                </div>

                <div class="border border-slate-200 rounded-lg p-3 space-y-1">
                  <div class="flex items-center justify-between">
                    <h4>Tổng tiền TBP (Tick)</h4>
                    <Tag :value="recData.reconciliation.fee_active_subtotal_vnd.matched ? 'KHỚP 100%' : 'CHÊNH LỆCH'" :severity="recData.reconciliation.fee_active_subtotal_vnd.matched ? 'success' : 'warn'" />
                  </div>
                  <div>Dữ liệu cũ: {{ formatMoney(recData.reconciliation.fee_active_subtotal_vnd.source) }} đ</div>
                  <div>Web App: {{ formatMoney(recData.reconciliation.fee_active_subtotal_vnd.target) }} đ</div>
                </div>
              </div>

              <!-- Bộ đếm cấp số -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-2">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <h3 class="text-slate-800">Bộ đếm cấp số tự động</h3>
                  <Button
                    label="Đồng bộ lại giá trị tối thiểu"
                    icon="pi pi-sync"
                    severity="secondary"
                    outlined
                    size="small"
                    :loading="syncingCounters"
                    @click="syncCounters"
                  />
                </div>
                <DataTable :value="recData.counters" paginator :rows="10" size="small" striped-rows>
                  <Column header="Khóa bộ đếm" field="counter_key" />
                  <Column header="Năm" field="nam" />
                  <Column header="Giá trị hiện tại" field="current_value" />
                  <Column header="Cập nhật gần nhất" field="updated_at" />
                </DataTable>
              </div>

              <!-- Anomalies -->
              <div class="border border-slate-200 rounded-lg p-3 space-y-2">
                <h3 class="text-slate-800">Dữ liệu lệch chuẩn đã ghi nhận khi chuyển đổi</h3>
                <div v-if="recData.anomalies_summary.length > 0" class="flex flex-wrap gap-1.5 pb-1">
                  <Tag
                    v-for="a in recData.anomalies_summary"
                    :key="a.anomaly_type"
                    :value="`${a.anomaly_type}: ${a.cnt}`"
                    severity="warn"
                  />
                </div>
                <DataTable :value="recData.recent_anomalies" paginator :rows="10" size="small" striped-rows responsive-layout="scroll">
                  <template #empty>
                    <div class="text-center py-4 text-slate-500">Không có anomaly nào được ghi nhận.</div>
                  </template>
                  <Column header="Bảng nguồn" field="source_table" style="width: 100px" />
                  <Column header="ID cũ" field="source_id" style="width: 80px" />
                  <Column header="Số HS" field="so_ho_so" style="width: 135px" />
                  <Column header="Loại lỗi" field="anomaly_type" style="width: 155px" />
                  <Column header="Cột" field="column_name" style="width: 150px" />
                  <Column header="Giá trị gốc" field="raw_value" />
                  <Column header="Chi tiết" field="detail" />
                </DataTable>
              </div>
            </div>
          </TabPanel>

          <!-- TAB 1: WORD TEMPLATES -->
          <TabPanel value="1">
            <div class="space-y-3 pt-2">
              <Message severity="info" :closable="false">
                Khi tải file Word (.docx) thật của đơn vị vào đúng mã biểu mẫu, hệ thống sẽ tự động điền các mã placeholder (#sohoso, #sogcn, #tenvn...) giữ nguyên 100% khung bảng, quốc huy, dấu và chữ ký mẫu. Nếu chưa tải lên, hệ thống tự dùng mẫu OOXML tích hợp sẵn.
              </Message>

              <DataTable :value="templates" :loading="loadingTemplates" size="small" striped-rows responsive-layout="scroll">
                <Column header="Biểu mẫu" style="min-width: 220px">
                  <template #body="{ data }">
                    <div class="text-slate-900">{{ data.label }}</div>
                    <div class="text-slate-500">File: {{ data.file }}</div>
                  </template>
                </Column>
                <Column header="Trạng thái" style="width: 145px">
                  <template #body="{ data }">
                    <Tag
                      :value="data.uploaded ? 'Đang dùng file mẫu' : 'Mẫu tích hợp sẵn'"
                      :severity="data.uploaded ? 'success' : 'secondary'"
                    />
                    <div v-if="data.uploaded" class="text-slate-500 mt-0.5">
                      {{ Math.round(data.size_bytes / 1024) }} KB · {{ data.updated_at }}
                    </div>
                  </template>
                </Column>
                <Column header="Các mã placeholder hỗ trợ" style="min-width: 280px">
                  <template #body="{ data }">
                    <div class="text-slate-600 break-words">{{ data.placeholders }}</div>
                  </template>
                </Column>
                <Column header="Thao tác" style="min-width: 205px">
                  <template #body="{ data }">
                    <div class="flex flex-wrap items-center gap-1.5">
                      <label class="inline-flex items-center gap-1 px-2.5 py-1 border border-sky-600 text-sky-700 rounded cursor-pointer hover:bg-sky-50">
                        <i class="pi pi-upload" />
                        <span>{{ uploadingKey === data.key ? 'Đang tải...' : 'Tải lên .docx' }}</span>
                        <input type="file" accept=".docx" class="hidden" @change="(e) => onUploadTemplate(data.key, e)" />
                      </label>
                      <Button
                        v-if="data.uploaded"
                        icon="pi pi-download"
                        severity="secondary"
                        text
                        rounded
                        size="small"
                        title="Tải về file mẫu hiện tại"
                        @click="downloadTemplate(data)"
                      />
                      <Button
                        v-if="data.uploaded"
                        icon="pi pi-trash"
                        severity="danger"
                        text
                        rounded
                        size="small"
                        title="Gỡ file mẫu tùy chỉnh"
                        @click="confirmDeleteTemplate(data)"
                      />
                    </div>
                  </template>
                </Column>
              </DataTable>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>
  </div>
</template>
