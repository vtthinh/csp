<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import Card from 'primevue/card'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Select from 'primevue/select'
import InputNumber from 'primevue/inputnumber'
import Checkbox from 'primevue/checkbox'
import Textarea from 'primevue/textarea'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import Dialog from 'primevue/dialog'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const toast = useToast()
const auth = useAuthStore()

const loading = ref(false)
const submitting = ref(false)
const canDelegate = ref(false)
const grantablePackages = ref([])
const staffList = ref([])
const givenList = ref([])
const receivedList = ref([])

const form = reactive({
  grantee_id: null,
  scope_keys: [],
  days: 3,
  reason: '',
})

const actionDialog = ref(false)
const actionMode = ref('return') // 'return' | 'revoke'
const actionTarget = ref(null)
const actionNote = ref('')
const actionSaving = ref(false)

const previewExpiry = computed(() => {
  const d = Number(form.days || 0)
  if (d < 1 || d >= 30) return 'Không hợp lệ (chọn 1 – 29 ngày)'
  const dt = new Date(Date.now() + d * 86400 * 1000)
  return dt.toLocaleString('vi-VN')
})

function staffLabel(s) {
  const unit = s.chucdanh || s.phongban || ''
  return unit ? `${s.hoten} — ${unit} (${s.email})` : `${s.hoten} (${s.email})`
}

function statusMeta(st) {
  switch (st) {
    case 'ACTIVE':
      return { label: 'Đang hiệu lực', severity: 'success' }
    case 'RETURNED':
      return { label: 'Đã trả lại', severity: 'info' }
    case 'REVOKED':
      return { label: 'Đã thu hồi', severity: 'warn' }
    case 'EXPIRED':
      return { label: 'Đã hết hạn', severity: 'secondary' }
    default:
      return { label: st, severity: 'secondary' }
  }
}

async function loadData() {
  loading.value = true
  try {
    const res = await http.get('/delegations')
    canDelegate.value = Boolean(res.can_delegate)
    grantablePackages.value = res.grantable_packages || []
    staffList.value = res.staff || []
    givenList.value = res.given || []
    receivedList.value = res.received || []
    if (canDelegate.value && form.scope_keys.length === 0 && grantablePackages.value.length > 0) {
      form.scope_keys = grantablePackages.value.map((p) => p.key)
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không tải được dữ liệu ủy quyền', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

async function submitDelegation() {
  if (!form.grantee_id) {
    toast.add({ severity: 'warn', summary: 'Thiếu cán bộ nhận', detail: 'Vui lòng chọn cán bộ được trao quyền.', life: 3500 })
    return
  }
  if (!form.scope_keys.length) {
    toast.add({ severity: 'warn', summary: 'Chưa chọn quyền', detail: 'Vui lòng chọn ít nhất 1 quyền phân công / phê duyệt để trao.', life: 3500 })
    return
  }
  const d = Number(form.days || 0)
  if (!Number.isInteger(d) || d < 1 || d >= 30) {
    toast.add({ severity: 'warn', summary: 'Số ngày không hợp lệ', detail: 'Số ngày ủy quyền phải là số nguyên nhỏ hơn 30 ngày (1 – 29 ngày).', life: 4000 })
    return
  }
  if (!form.reason.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Bắt buộc nhập nội dung / lý do trao quyền để lưu nhật ký.', life: 3500 })
    return
  }

  submitting.value = true
  try {
    const res = await http.post('/delegations', {
      grantee_id: form.grantee_id,
      scope_keys: form.scope_keys,
      days: d,
      reason: form.reason.trim(),
    })
    toast.add({ severity: 'success', summary: 'Đã trao quyền tạm thời', detail: res.message, life: 4500 })
    form.grantee_id = null
    form.reason = ''
    await Promise.all([loadData(), auth.fetchMe()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không thể trao quyền', detail: err.message, life: 4500 })
  } finally {
    submitting.value = false
  }
}

function openActionDialog(mode, row) {
  actionMode.value = mode
  actionTarget.value = row
  actionNote.value = ''
  actionDialog.value = true
}

async function confirmAction() {
  if (!actionTarget.value) return
  actionSaving.value = true
  try {
    const endpoint = actionMode.value === 'return'
      ? `/delegations/${actionTarget.value.id}/return`
      : `/delegations/${actionTarget.value.id}/revoke`
    const res = await http.post(endpoint, { reason: actionNote.value.trim() })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4000 })
    actionDialog.value = false
    await Promise.all([loadData(), auth.fetchMe()])
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Thao tác thất bại', detail: err.message, life: 4500 })
  } finally {
    actionSaving.value = false
  }
}

onMounted(loadData)
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Ủy quyền Phân công &amp; Phê duyệt tạm thời</h1>
        <p class="text-slate-500 mt-0.5">
          Người có quyền phân công hoặc phê duyệt có thể trao quyền có thời hạn (&lt; 30 ngày) cho bất kỳ cán bộ nào trong danh sách. Mọi thao tác đều lưu nhật ký hệ thống; khi hết hạn hoặc người nhận chủ động trả lại, quyền tự động trở về như cũ.
        </p>
      </div>
      <Button icon="pi pi-refresh" severity="secondary" outlined size="small" :loading="loading" @click="loadData" />
    </div>

    <!-- Form Trao quyền (chỉ người có quyền phân công / phê duyệt gốc) -->
    <Card v-if="canDelegate" class="border border-slate-200 shadow-xs">
      <template #title>
        <span class="text-slate-800">Trao quyền tạm thời mới (tối đa 29 ngày)</span>
      </template>
      <template #content>
        <div class="grid grid-cols-1 lg:grid-cols-12 gap-4">
          <div class="lg:col-span-6 space-y-3">
            <div class="space-y-1">
              <label class="block text-slate-700">Chọn cán bộ nhận ủy quyền *</label>
              <Select
                v-model="form.grantee_id"
                :options="staffList"
                :option-label="staffLabel"
                option-value="id"
                filter
                placeholder="Tìm và chọn cán bộ bất kỳ trong danh sách..."
                class="w-full"
              />
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div class="space-y-1">
                <label class="block text-slate-700">Số ngày hiệu lực (1 – 29 ngày) *</label>
                <InputNumber v-model="form.days" :min="1" :max="29" show-buttons fluid />
              </div>
              <div class="space-y-1">
                <label class="block text-slate-700">Dự kiến hết hạn lúc</label>
                <div class="px-3 py-2 rounded border border-slate-200 bg-slate-50 text-slate-700">
                  {{ previewExpiry }}
                </div>
              </div>
            </div>

            <div class="space-y-1">
              <label class="block text-slate-700">Nội dung / Lý do trao quyền *</label>
              <Textarea
                v-model="form.reason"
                rows="3"
                placeholder="Ghi rõ nội dung công việc / lý do ủy quyền (lưu bắt buộc vào Nhật ký hệ thống)..."
                class="w-full"
              />
            </div>
          </div>

          <div class="lg:col-span-6 space-y-2">
            <label class="block text-slate-700">Chọn nhóm quyền trao (thuộc quyền gốc của bạn) *</label>
            <div class="space-y-2">
              <label
                v-for="pkg in grantablePackages"
                :key="pkg.key"
                class="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50/60 p-3 cursor-pointer hover:border-sky-300"
              >
                <Checkbox v-model="form.scope_keys" :value="pkg.key" class="mt-0.5" />
                <div class="min-w-0 flex-1">
                  <div class="text-slate-900">{{ pkg.label }}</div>
                  <div class="text-[12px] text-slate-500 mt-0.5">{{ pkg.description }}</div>
                </div>
              </label>
            </div>

            <div class="pt-2 flex justify-end">
              <Button
                label="Xác nhận trao quyền"
                icon="pi pi-send"
                size="small"
                :loading="submitting"
                @click="submitDelegation"
              />
            </div>
          </div>
        </div>
      </template>
    </Card>

    <Message v-else severity="info" :closable="false">
      Tài khoản của bạn hiện không có quyền gốc Phân công / Phê duyệt để trao cho người khác. Nếu đang được lãnh đạo trao quyền tạm thời, bạn có thể theo dõi và chủ động <strong>Trả lại quyền</strong> ở bảng bên dưới.
    </Message>

    <!-- Danh sách quyền nhận vào -->
    <Card class="border border-slate-200 shadow-xs">
      <template #title>
        <span class="text-slate-800">Quyền tạm thời tôi được trao</span>
      </template>
      <template #content>
        <DataTable :value="receivedList" size="small" striped-rows responsive-layout="scroll">
          <template #empty>
            <div class="text-center py-6 text-slate-500">Bạn chưa từng nhận ủy quyền tạm thời nào.</div>
          </template>
          <Column header="Người trao quyền" style="min-width: 150px">
            <template #body="{ data }">{{ data.grantor_name }}</template>
          </Column>
          <Column header="Nhóm quyền được trao" style="min-width: 220px">
            <template #body="{ data }">
              <div class="flex flex-wrap gap-1">
                <Tag v-for="lbl in data.scope_labels" :key="lbl" :value="lbl" severity="info" />
              </div>
            </template>
          </Column>
          <Column header="Nội dung trao quyền" style="min-width: 220px">
            <template #body="{ data }">{{ data.reason }}</template>
          </Column>
          <Column header="Thời hạn" style="min-width: 185px">
            <template #body="{ data }">
              <div>{{ data.days }} ngày</div>
              <div class="text-[12px] text-slate-500">{{ data.starts_at }} → {{ data.expires_at }}</div>
            </template>
          </Column>
          <Column header="Trạng thái" style="min-width: 145px">
            <template #body="{ data }">
              <Tag :value="statusMeta(data.status).label" :severity="statusMeta(data.status).severity" />
              <div v-if="data.ended_at" class="text-[11px] text-slate-400 mt-0.5">{{ data.ended_at }}</div>
            </template>
          </Column>
          <Column header="Thao tác" style="min-width: 135px">
            <template #body="{ data }">
              <Button
                v-if="data.status === 'ACTIVE'"
                label="Trả lại quyền"
                icon="pi pi-undo"
                severity="warn"
                size="small"
                @click="openActionDialog('return', data)"
              />
              <span v-else class="text-slate-400">{{ data.end_note || '—' }}</span>
            </template>
          </Column>
        </DataTable>
      </template>
    </Card>

    <!-- Lịch sử quyền đã trao -->
    <Card v-if="canDelegate || givenList.length > 0" class="border border-slate-200 shadow-xs">
      <template #title>
        <span class="text-slate-800">Lịch sử quyền tôi đã trao cho người khác</span>
      </template>
      <template #content>
        <DataTable :value="givenList" size="small" striped-rows responsive-layout="scroll">
          <template #empty>
            <div class="text-center py-6 text-slate-500">Bạn chưa trao quyền tạm thời cho ai.</div>
          </template>
          <Column header="Người nhận quyền" style="min-width: 150px">
            <template #body="{ data }">{{ data.grantee_name }}</template>
          </Column>
          <Column header="Nhóm quyền đã trao" style="min-width: 220px">
            <template #body="{ data }">
              <div class="flex flex-wrap gap-1">
                <Tag v-for="lbl in data.scope_labels" :key="lbl" :value="lbl" severity="info" />
              </div>
            </template>
          </Column>
          <Column header="Nội dung trao quyền" style="min-width: 220px">
            <template #body="{ data }">{{ data.reason }}</template>
          </Column>
          <Column header="Thời hạn" style="min-width: 185px">
            <template #body="{ data }">
              <div>{{ data.days }} ngày</div>
              <div class="text-[12px] text-slate-500">{{ data.starts_at }} → {{ data.expires_at }}</div>
            </template>
          </Column>
          <Column header="Trạng thái" style="min-width: 145px">
            <template #body="{ data }">
              <Tag :value="statusMeta(data.status).label" :severity="statusMeta(data.status).severity" />
              <div v-if="data.ended_at" class="text-[11px] text-slate-400 mt-0.5">{{ data.ended_at }}</div>
            </template>
          </Column>
          <Column header="Thao tác / Ghi chú" style="min-width: 150px">
            <template #body="{ data }">
              <Button
                v-if="data.status === 'ACTIVE'"
                label="Thu hồi sớm"
                icon="pi pi-times-circle"
                severity="danger"
                outlined
                size="small"
                @click="openActionDialog('revoke', data)"
              />
              <span v-else class="text-slate-400">{{ data.end_note || '—' }}</span>
            </template>
          </Column>
        </DataTable>
      </template>
    </Card>

    <!-- Dialog Trả lại / Thu hồi ủy quyền -->
    <Dialog
      v-model:visible="actionDialog"
      :header="actionMode === 'return' ? 'Xác nhận Trả lại quyền ủy quyền' : 'Xác nhận Thu hồi quyền đã trao'"
      modal
      :style="{ width: '460px' }"
    >
      <div v-if="actionTarget" class="space-y-3">
        <Message :severity="actionMode === 'return' ? 'info' : 'warn'" :closable="false">
          <template v-if="actionMode === 'return'">
            Sau khi trả lại, các quyền được <strong>{{ actionTarget.grantor_name }}</strong> trao sẽ kết thúc ngay lập tức và tài khoản của bạn quay về đúng quyền ban đầu.
          </template>
          <template v-else>
            Thu hồi quyền tạm thời đã trao cho <strong>{{ actionTarget.grantee_name }}</strong> trước thời hạn và ghi vào Nhật ký hệ thống.
          </template>
        </Message>
        <div class="space-y-1">
          <label class="block text-slate-700">Ghi chú / Lý do (tùy chọn)</label>
          <Textarea v-model="actionNote" rows="3" class="w-full" />
        </div>
      </div>
      <template #footer>
        <Button label="Đóng" severity="secondary" text size="small" @click="actionDialog = false" />
        <Button
          :label="actionMode === 'return' ? 'Xác nhận trả lại' : 'Thu hồi ngay'"
          :severity="actionMode === 'return' ? 'warn' : 'danger'"
          size="small"
          :loading="actionSaving"
          @click="confirmAction"
        />
      </template>
    </Dialog>
  </div>
</template>
