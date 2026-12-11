<script setup>
import { computed, onBeforeUnmount, reactive, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import Dialog from 'primevue/dialog'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import Textarea from 'primevue/textarea'
import Checkbox from 'primevue/checkbox'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { clearLastApiError, getLastApiError, http } from '@/api/http'

const props = defineProps({
  visible: { type: Boolean, default: false },
  mode: { type: String, default: 'staff' }, // 'staff' | 'portal'
})

const emit = defineEmits(['update:visible', 'submitted'])

const route = useRoute()
const toast = useToast()

const activeTab = ref('0')
const submitting = ref(false)
const loadingHistory = ref(false)
const myItems = ref([])
const screenshotFile = ref(null)
const screenshotPreview = ref('')
const lastErrorSnapshot = ref(null)

const form = reactive({
  report_type: 'ERROR',
  severity: 'MEDIUM',
  title: '',
  description: '',
  include_context: true,
})

const typeOptions = [
  { label: 'Báo lỗi phần mềm / Lỗi thao tác', value: 'ERROR' },
  { label: 'Góp ý quy trình / Giao diện', value: 'FEEDBACK' },
  { label: 'Đề xuất cải tiến tính năng', value: 'IMPROVEMENT' },
]

const severityOptions = [
  { label: 'Thấp (không ảnh hưởng công việc)', value: 'LOW' },
  { label: 'Trung bình', value: 'MEDIUM' },
  { label: 'Cao (ảnh hưởng xử lý hồ sơ)', value: 'HIGH' },
  { label: 'Khẩn cấp (không thao tác được)', value: 'CRITICAL' },
]

const apiPrefix = computed(() => (props.mode === 'portal' ? '/portal/feedbacks' : '/feedbacks'))
const screenshotUrlBase = computed(() =>
  props.mode === 'portal' ? '/api/v1/portal/feedbacks' : '/api/v1/feedbacks',
)

function statusMeta(st) {
  switch (st) {
    case 'IN_PROGRESS':
      return { label: 'Đang xử lý', severity: 'warn' }
    case 'RESOLVED':
      return { label: 'Đã khắc phục', severity: 'success' }
    case 'CLOSED':
      return { label: 'Đã đóng', severity: 'secondary' }
    default:
      return { label: 'Mới tiếp nhận', severity: 'info' }
  }
}

function typeMeta(t) {
  switch (t) {
    case 'FEEDBACK':
      return { label: 'Góp ý', severity: 'info' }
    case 'IMPROVEMENT':
      return { label: 'Cải tiến', severity: 'success' }
    default:
      return { label: 'Báo lỗi', severity: 'danger' }
  }
}

function clearScreenshot() {
  if (screenshotPreview.value) {
    URL.revokeObjectURL(screenshotPreview.value)
  }
  screenshotPreview.value = ''
  screenshotFile.value = null
}

function attachScreenshotFile(file) {
  if (!file) return
  const okTypes = ['image/png', 'image/jpeg', 'image/webp']
  const ext = (file.name || '').split('.').pop()?.toLowerCase() || ''
  if (!okTypes.includes(file.type) && !['png', 'jpg', 'jpeg', 'webp'].includes(ext)) {
    toast.add({
      severity: 'warn',
      summary: 'Định dạng ảnh chưa hỗ trợ',
      detail: 'Vui lòng chọn ảnh PNG, JPG hoặc WEBP (hoặc dán ảnh chụp màn hình).',
      life: 4000,
    })
    return
  }
  if (file.size > 5 * 1024 * 1024) {
    toast.add({
      severity: 'warn',
      summary: 'Ảnh quá lớn',
      detail: 'Dung lượng ảnh tối đa 5 MB.',
      life: 4000,
    })
    return
  }
  clearScreenshot()
  screenshotFile.value = file
  screenshotPreview.value = URL.createObjectURL(file)
}

function onSelectFile(event) {
  const f = event.target?.files?.[0]
  event.target.value = ''
  if (f) attachScreenshotFile(f)
}

function onPasteImage(event) {
  if (!props.visible) return
  const items = event.clipboardData?.items || []
  for (const item of items) {
    if (item.type && item.type.startsWith('image/')) {
      const blob = item.getAsFile()
      if (blob) {
        const ext = item.type === 'image/jpeg' ? 'jpg' : (item.type === 'image/webp' ? 'webp' : 'png')
        const named = new File([blob], `screenshot_${Date.now()}.${ext}`, { type: item.type })
        attachScreenshotFile(named)
        toast.add({ severity: 'info', summary: 'Đã dán ảnh chụp màn hình', life: 2200 })
        break
      }
    }
  }
}

async function loadMyFeedbacks() {
  loadingHistory.value = true
  try {
    const res = await http.get(`${apiPrefix.value}/my`, { silent: true })
    myItems.value = res?.items || []
  } catch {
    myItems.value = []
  } finally {
    loadingHistory.value = false
  }
}

function resetForm() {
  form.report_type = 'ERROR'
  form.severity = 'MEDIUM'
  form.title = ''
  form.description = ''
  form.include_context = true
  clearScreenshot()
}

async function submitFeedback() {
  if (!form.title.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu tiêu đề', detail: 'Vui lòng nhập tiêu đề ngắn gọn.', life: 3000 })
    return
  }
  if (!form.description.trim()) {
    toast.add({ severity: 'warn', summary: 'Thiếu nội dung', detail: 'Vui lòng mô tả chi tiết vấn đề hoặc góp ý.', life: 3000 })
    return
  }

  submitting.value = true
  try {
    const fd = new FormData()
    fd.append('report_type', form.report_type)
    fd.append('severity', form.severity)
    fd.append('title', form.title.trim())
    fd.append('description', form.description.trim())

    if (form.include_context) {
      fd.append('page_url', window.location.pathname + window.location.search)
      fd.append('page_title', route.meta?.title || document.title || '')
      fd.append('browser_info', navigator.userAgent || '')
      if (lastErrorSnapshot.value) {
        fd.append(
          'error_detail',
          `[${lastErrorSnapshot.value.at}] ${lastErrorSnapshot.value.method} ${lastErrorSnapshot.value.path} -> HTTP ${lastErrorSnapshot.value.status} (${lastErrorSnapshot.value.code}): ${lastErrorSnapshot.value.message}`,
        )
      }
    }
    if (screenshotFile.value) {
      fd.append('screenshot', screenshotFile.value)
    }

    const res = await http.post(apiPrefix.value, fd)
    toast.add({
      severity: 'success',
      summary: 'Đã gửi tới Quản trị viên',
      detail: res?.message || 'Cảm ơn phản hồi của bạn.',
      life: 4500,
    })
    clearLastApiError()
    lastErrorSnapshot.value = null
    resetForm()
    activeTab.value = '1'
    await loadMyFeedbacks()
    emit('submitted', res?.item)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không gửi được phản hồi', detail: err?.message || '', life: 4500 })
  } finally {
    submitting.value = false
  }
}

watch(
  () => props.visible,
  (isOpen) => {
    if (isOpen) {
      activeTab.value = '0'
      lastErrorSnapshot.value = getLastApiError()
      if (lastErrorSnapshot.value && !form.title) {
        form.report_type = 'ERROR'
        form.severity = Number(lastErrorSnapshot.value.status || 0) >= 500 ? 'HIGH' : 'MEDIUM'
      }
      loadMyFeedbacks()
      window.addEventListener('paste', onPasteImage)
    } else {
      window.removeEventListener('paste', onPasteImage)
    }
  },
)

onBeforeUnmount(() => {
  window.removeEventListener('paste', onPasteImage)
  clearScreenshot()
})
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    header="Góp ý & Báo lỗi gửi Quản trị viên (Admin)"
    class="w-full max-w-2xl mx-4"
    @update:visible="(val) => emit('update:visible', val)"
  >
    <Tabs v-model:value="activeTab">
      <TabList>
        <Tab value="0">Gửi phản hồi mới</Tab>
        <Tab value="1">Lịch sử đã gửi ({{ myItems.length }})</Tab>
      </TabList>

      <TabPanels>
        <!-- TAB 0: FORM GỬI PHẢN HỒI -->
        <TabPanel value="0">
          <div class="space-y-3 pt-2 text-[13px]">
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-slate-700 font-medium mb-1">Loại phản ánh</label>
                <Select
                  v-model="form.report_type"
                  :options="typeOptions"
                  option-label="label"
                  option-value="value"
                  fluid
                />
              </div>
              <div>
                <label class="block text-slate-700 font-medium mb-1">Mức độ ưu tiên</label>
                <Select
                  v-model="form.severity"
                  :options="severityOptions"
                  option-label="label"
                  option-value="value"
                  fluid
                />
              </div>
            </div>

            <div>
              <label class="block text-slate-700 font-medium mb-1">Tiêu đề tóm tắt *</label>
              <InputText
                v-model="form.title"
                fluid
                placeholder="VD: Không xuất được file Word ở bước Thẩm định nội bộ..."
              />
            </div>

            <div>
              <label class="block text-slate-700 font-medium mb-1">Mô tả chi tiết *</label>
              <Textarea
                v-model="form.description"
                rows="4"
                fluid
                placeholder="Mô tả bước bạn đã thao tác, mã hồ sơ liên quan (nếu có) hoặc nội dung góp ý..."
              />
            </div>

            <!-- Đính kèm ảnh chụp màn hình -->
            <div class="border border-dashed border-slate-300 rounded-lg p-3 bg-slate-50/70 space-y-2">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <span class="text-slate-700 font-medium">Ảnh chụp màn hình minh họa (không bắt buộc, ≤ 5 MB)</span>
                <div class="flex items-center gap-2">
                  <label class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded border border-slate-300 bg-white text-slate-700 hover:bg-slate-100 cursor-pointer">
                    <i class="pi pi-image text-xs" />
                    <span>Chọn ảnh (PNG/JPG/WEBP)</span>
                    <input type="file" accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp" class="hidden" @change="onSelectFile" />
                  </label>
                  <Button
                    v-if="screenshotFile"
                    icon="pi pi-times"
                    label="Bỏ ảnh"
                    severity="danger"
                    text
                    size="small"
                    @click="clearScreenshot"
                  />
                </div>
              </div>
              <div v-if="!screenshotPreview" class="text-xs text-slate-500">
                Mẹo: Bạn có thể bấm <kbd class="px-1 py-0.5 bg-white border rounded">Ctrl + V</kbd> (hoặc <kbd class="px-1 py-0.5 bg-white border rounded">Cmd + V</kbd>) để dán trực tiếp ảnh vừa chụp màn hình vào đây.
              </div>
              <div v-else class="pt-1">
                <img :src="screenshotPreview" alt="Xem trước ảnh lỗi" class="max-h-48 rounded border border-slate-300 object-contain bg-white" />
              </div>
            </div>

            <!-- Ngữ cảnh kỹ thuật & lỗi gần nhất -->
            <div class="rounded-lg border border-slate-200 bg-slate-50 p-2.5 space-y-1.5">
              <label class="flex items-center gap-2 cursor-pointer">
                <Checkbox v-model="form.include_context" :binary="true" />
                <span class="text-slate-700">Tự động đính kèm trang đang mở &amp; thông tin lỗi hệ thống gần nhất để Admin kiểm tra nhanh</span>
              </label>
              <div v-if="form.include_context" class="text-xs text-slate-500 pl-6 space-y-0.5">
                <div>Trang: <span class="font-mono text-slate-700">{{ route.fullPath }}</span></div>
                <div v-if="lastErrorSnapshot" class="text-rose-700">
                  Lỗi vừa ghi nhận: {{ lastErrorSnapshot.method }} {{ lastErrorSnapshot.path }} (HTTP {{ lastErrorSnapshot.status }}) — {{ lastErrorSnapshot.message }}
                </div>
              </div>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
              <Button label="Đóng" severity="secondary" text size="small" @click="emit('update:visible', false)" />
              <Button
                label="Gửi cho Admin"
                icon="pi pi-send"
                size="small"
                :loading="submitting"
                @click="submitFeedback"
              />
            </div>
          </div>
        </TabPanel>

        <!-- TAB 1: LỊCH SỬ ĐÃ GỬI -->
        <TabPanel value="1">
          <div class="pt-2 space-y-2.5 max-h-[60vh] overflow-y-auto text-[13px]">
            <div class="flex justify-end">
              <Button label="Làm mới" icon="pi pi-refresh" text size="small" :loading="loadingHistory" @click="loadMyFeedbacks" />
            </div>

            <Message v-if="!loadingHistory && myItems.length === 0" severity="info" :closable="false">
              Bạn chưa gửi góp ý hoặc báo lỗi nào.
            </Message>

            <div
              v-for="item in myItems"
              :key="item.id"
              class="border border-slate-200 rounded-lg p-3 bg-white space-y-2"
            >
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="flex flex-wrap items-center gap-1.5">
                  <span class="font-mono text-xs text-slate-500">{{ item.report_code }}</span>
                  <Tag :value="typeMeta(item.report_type).label" :severity="typeMeta(item.report_type).severity" />
                  <Tag :value="statusMeta(item.status).label" :severity="statusMeta(item.status).severity" />
                </div>
                <span class="text-xs text-slate-400">{{ item.created_at }}</span>
              </div>

              <div class="font-semibold text-slate-800">{{ item.title }}</div>
              <div class="text-slate-600 whitespace-pre-line">{{ item.description }}</div>

              <div v-if="item.has_screenshot">
                <a
                  :href="`${screenshotUrlBase}/${item.id}/screenshot`"
                  target="_blank"
                  rel="noopener"
                  class="text-xs text-sky-600 hover:underline inline-flex items-center gap-1"
                >
                  <i class="pi pi-image" /> Xem ảnh chụp màn hình đã đính kèm
                </a>
              </div>

              <div v-if="item.admin_note" class="rounded bg-emerald-50 border border-emerald-200 p-2.5 text-slate-700">
                <div class="text-xs font-semibold text-emerald-800">
                  Phản hồi từ Quản trị viên ({{ item.handled_by_name || 'Admin' }} · {{ item.handled_at || '' }}):
                </div>
                <div class="mt-0.5 whitespace-pre-line">{{ item.admin_note }}</div>
              </div>
            </div>
          </div>
        </TabPanel>
      </TabPanels>
    </Tabs>
  </Dialog>
</template>
