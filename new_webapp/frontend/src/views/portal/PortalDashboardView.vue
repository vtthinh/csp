<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import Select from 'primevue/select'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { usePortalAuthStore } from '@/stores/portalAuth'

const router = useRouter()
const toast = useToast()
const portalAuth = usePortalAuthStore()

const loading = ref(false)
const items = ref([])
const statusFilter = ref('')

const REGION_LABEL = {
  A: 'Miền Bắc (HN)',
  B: 'Miền Nam (HCM)',
  C: 'Miền Trung (ĐN)',
}

const statusOptions = [
  { label: 'Tất cả trạng thái', value: '' },
  { label: 'KH đăng ký mới', value: 'KH đăng ký mới' },
  { label: 'Chờ bổ sung hồ sơ', value: 'Chờ bổ sung hồ sơ' },
  { label: 'Chờ phân công', value: 'Chờ phân công' },
  { label: 'Đang xử lý', value: 'Đang xử lý' },
]

const needSupplementCount = computed(() =>
  items.value.filter((it) => String(it.trang_thai_summary || '').includes('Chờ bổ sung hồ sơ')).length
)

function statusSeverity(st) {
  const s = String(st || '')
  if (s.includes('Chờ bổ sung')) return 'danger'
  if (s.includes('KH đăng ký mới')) return 'warn'
  if (s.includes('Hoàn thành') || s.includes('Đã trả GCN')) return 'success'
  return 'info'
}

function formatSize(bytes) {
  const mb = Number(bytes || 0) / (1024 * 1024)
  if (mb >= 1) return `${mb.toFixed(2)} MB`
  return `${Math.max(1, Math.round(Number(bytes || 0) / 1024))} KB`
}

async function loadDossiers() {
  loading.value = true
  try {
    const res = await http.get('/portal/dossiers', {
      params: { trang_thai: statusFilter.value },
    })
    items.value = res.items || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được danh sách hồ sơ', detail: err?.message || '', life: 4000 })
  } finally {
    loading.value = false
  }
}

onMounted(loadDossiers)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white border border-slate-200 rounded-xl p-4 flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-base font-bold text-slate-900">Hồ sơ Chứng nhận Hợp quy trực tuyến</h1>
        <p class="text-slate-500 mt-0.5">
          Doanh nghiệp: <strong>{{ portalAuth.enterprise?.don_vi_de_nghi_cnhq_vn }}</strong>
          <span v-if="portalAuth.enterprise?.ma_so_dn"> · MST: {{ portalAuth.enterprise.ma_so_dn }}</span>
        </p>
      </div>
      <div class="flex flex-wrap items-center gap-2">
        <Select
          v-model="statusFilter"
          :options="statusOptions"
          option-label="label"
          option-value="value"
          class="w-48"
          @change="loadDossiers"
        />
        <Button
          icon="pi pi-refresh"
          severity="secondary"
          outlined
          size="small"
          :loading="loading"
          @click="loadDossiers"
        />
        <Button
          label="Nộp hồ sơ mới"
          icon="pi pi-plus"
          size="small"
          :disabled="portalAuth.mustChangePassword"
          @click="router.push({ name: 'portal-dossier-new' })"
        />
      </div>
    </div>

    <Message v-if="needSupplementCount > 0" severity="warn" :closable="false">
      Có <strong>{{ needSupplementCount }}</strong> hồ sơ đang ở trạng thái <strong>Chờ bổ sung hồ sơ</strong>. Vui lòng bấm vào hồ sơ tương ứng để xem nội dung yêu cầu và gửi lại.
    </Message>

    <div class="bg-white border border-slate-200 rounded-xl overflow-hidden">
      <DataTable :value="items" :loading="loading" paginator :rows="15" striped-rows size="small" responsive-layout="scroll">
        <template #empty>
          <div class="py-10 text-center text-slate-500 space-y-2">
            <div>Quý doanh nghiệp chưa có hồ sơ đăng ký trực tuyến nào.</div>
            <Button
              label="Tạo & Nộp hồ sơ mới ngay"
              icon="pi pi-plus"
              size="small"
              :disabled="portalAuth.mustChangePassword"
              @click="router.push({ name: 'portal-dossier-new' })"
            />
          </div>
        </template>

        <Column header="Mã / Số hồ sơ" style="min-width: 155px">
          <template #body="{ data }">
            <button
              type="button"
              class="font-semibold text-sky-700 hover:underline cursor-pointer text-left"
              @click="router.push({ name: 'portal-dossier-edit', params: { id: data.id } })"
            >
              {{ data.so_ho_so }}
            </button>
            <div class="text-xs text-slate-500">{{ REGION_LABEL[data.ma_i] || data.ma_i }}</div>
          </template>
        </Column>

        <Column header="Sản phẩm & Ký hiệu" style="min-width: 240px">
          <template #body="{ data }">
            <div class="text-slate-800 line-clamp-1">{{ data.ten_sp_summary || '-' }}</div>
            <div class="text-xs text-slate-500 line-clamp-1">{{ data.ky_hieu_summary || '-' }} ({{ data.product_count }} SP)</div>
          </template>
        </Column>

        <Column header="Trạng thái & Ghi chú trả lại" style="min-width: 230px">
          <template #body="{ data }">
            <Tag :value="data.trang_thai_summary || 'KH đăng ký mới'" :severity="statusSeverity(data.trang_thai_summary)" />
            <div
              v-if="data.online_return_reason && String(data.trang_thai_summary || '').includes('Chờ bổ sung')"
              class="text-xs text-rose-700 mt-1 line-clamp-2"
              :title="data.online_return_reason"
            >
              Yêu cầu bổ sung: {{ data.online_return_reason }}
            </div>
          </template>
        </Column>

        <Column header="Đính kèm" style="width: 120px">
          <template #body="{ data }">
            <div class="text-slate-700">{{ data.attachment_count }} tệp</div>
            <div v-if="data.attachment_count > 0" class="text-xs text-slate-500">{{ formatSize(data.attachment_bytes) }}</div>
          </template>
        </Column>

        <Column header="Ngày nộp / Tiếp nhận" style="width: 155px">
          <template #body="{ data }">
            <div class="text-xs text-slate-700">Nộp: {{ data.online_submitted_at || data.ngay_dang_ky || '-' }}</div>
            <div v-if="data.ngay_tiep_nhan" class="text-xs text-emerald-700">Tiếp nhận: {{ data.ngay_tiep_nhan }}</div>
          </template>
        </Column>

        <Column header="Thao tác" style="width: 120px">
          <template #body="{ data }">
            <Button
              :label="String(data.trang_thai_summary || '').includes('Chờ bổ sung') ? 'Bổ sung' : 'Xem / Sửa'"
              :icon="String(data.trang_thai_summary || '').includes('Chờ bổ sung') ? 'pi pi-exclamation-circle' : 'pi pi-eye'"
              :severity="String(data.trang_thai_summary || '').includes('Chờ bổ sung') ? 'warn' : 'info'"
              outlined
              size="small"
              @click="router.push({ name: 'portal-dossier-edit', params: { id: data.id } })"
            />
          </template>
        </Column>
      </DataTable>
    </div>
  </div>
</template>
