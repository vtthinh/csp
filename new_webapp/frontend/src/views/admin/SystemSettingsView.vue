<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import Card from 'primevue/card'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const toast = useToast()
const loading = ref(false)
const saving = ref(false)
const leaders = ref([])
const requiredFieldCatalog = ref([])
const fieldSearch = ref('')
const testingNas = ref(false)
const testingEmail = ref(false)
const testEmailTo = ref('')
const nasTestResult = ref(null)
const emailTestResult = ref(null)

const form = reactive({
  signing_leader_name: '',
  signing_leader_title_gcn: '',
  signing_leader_title_tbp: '',
  bank_name: '',
  bank_account_name: '',
  bank_account_number: '',
  fee_effective_date_v2: '2026-07-30',
  fee_sxtn_sample_price_v2: 2100000,
  fee_vat_rate: 10,
  pt7_method_fee_mode: 'lot_count',
  deadline_pt3: 5,
  deadline_pt7: 15,
  deadline_pt1: 7,
  deadline_pt5: 15,
  qr_api_endpoint: 'https://api-dashboard.tqc.gov.vn/api/qr/generate',
  them_y_kien: true,
  sua_y_kien: false,
  xoa_y_kien: false,
  required_fields_tdnb: ['cnhq_products.quy_chuan_ky_thuat'],
  online_storage_mode: 'hosting',
  online_nas_api_url: 'https://vtthinh.io.vn/itqc/modules/apinas.php',
  online_nas_base_folder: '/KIEMDINH/HoSoOnline',
  online_max_total_mb: 150,
  portal_public_url: '',
  mail_transport: 'smtp',
  smtp_host: '',
  smtp_port: 587,
  smtp_encryption: 'tls',
  smtp_username: '',
  smtp_password: '',
  mail_from_address: '',
  mail_from_name: 'Trung tâm Chứng nhận Hợp quy',
})

const storageModeOptions = [
  { label: 'Lưu trực tiếp trên Hosting (thư mục bảo vệ)', value: 'hosting' },
  { label: 'Lưu qua NAS Gateway (apinas.php)', value: 'nas' },
]

const mailTransportOptions = [
  { label: 'SMTP (khuyến nghị, hỗ trợ STARTTLS / SSL)', value: 'smtp' },
  { label: 'Hàm PHP mail() mặc định trên Hosting', value: 'php_mail' },
]

const smtpEncryptionOptions = [
  { label: 'STARTTLS (cổng 587)', value: 'tls' },
  { label: 'SSL / SMTPS (cổng 465)', value: 'ssl' },
  { label: 'Không mã hóa (cổng 25)', value: 'none' },
]

const pt7ModeOptions = [
  { label: 'Theo số lượng lô hàng (ModBaoPhi — mặc định đã chốt)', value: 'lot_count' },
  { label: 'Theo số ĐK KTCL distinct (frmTbp cũ)', value: 'dk_ktcl_distinct' },
]

async function loadSettings() {
  loading.value = true
  try {
    const data = await http.get('/admin/settings')
    const s = data.settings || {}
    leaders.value = data.leaders || []

    form.signing_leader_name = s.signing_leader_name?.value || ''
    form.signing_leader_title_gcn = s.signing_leader_title_gcn?.value || ''
    form.signing_leader_title_tbp = s.signing_leader_title_tbp?.value || ''

    const bank = s.bank_account_unified?.value || {}
    form.bank_name = bank.bank_name || ''
    form.bank_account_name = bank.account_name || ''
    form.bank_account_number = bank.account_number || ''

    form.fee_effective_date_v2 = s.fee_effective_date_v2?.value || '2026-07-30'
    form.fee_sxtn_sample_price_v2 = Number(s.fee_sxtn_sample_price_v2?.value ?? 2100000)
    form.fee_vat_rate = Number(s.fee_vat_rate?.value ?? 10)
    form.pt7_method_fee_mode = s.pt7_method_fee_mode?.value || 'lot_count'

    const dl = s.deadline_workdays?.value || {}
    form.deadline_pt1 = Number(dl['1'] ?? 7)
    form.deadline_pt3 = Number(dl['3'] ?? 5)
    form.deadline_pt5 = Number(dl['5'] ?? 15)
    form.deadline_pt7 = Number(dl['7'] ?? 15)

    form.qr_api_endpoint = s.qr_api_endpoint?.value || 'https://api-dashboard.tqc.gov.vn/api/qr/generate'

    const cc = data.comment_config || {}
    form.them_y_kien = Boolean(cc.them_y_kien)
    form.sua_y_kien = Boolean(cc.sua_y_kien)
    form.xoa_y_kien = Boolean(cc.xoa_y_kien)

    requiredFieldCatalog.value = data.required_field_catalog || []
    form.required_fields_tdnb = Array.isArray(s.required_fields_tdnb?.value)
      ? [...s.required_fields_tdnb.value]
      : ['cnhq_products.quy_chuan_ky_thuat']

    form.online_storage_mode = s.online_storage_mode?.value || 'hosting'
    form.online_nas_api_url = s.online_nas_api_url?.value || 'https://vtthinh.io.vn/itqc/modules/apinas.php'
    form.online_nas_base_folder = s.online_nas_base_folder?.value || '/KIEMDINH/HoSoOnline'
    form.online_max_total_mb = Number(s.online_max_total_mb?.value ?? 150)
    form.portal_public_url = s.portal_public_url?.value || ''

    form.mail_transport = s.mail_transport?.value || 'smtp'
    form.smtp_host = s.smtp_host?.value || ''
    form.smtp_port = Number(s.smtp_port?.value ?? 587)
    form.smtp_encryption = s.smtp_encryption?.value || 'tls'
    form.smtp_username = s.smtp_username?.value || ''
    form.smtp_password = s.smtp_password?.value || ''
    form.mail_from_address = s.mail_from_address?.value || ''
    form.mail_from_name = s.mail_from_name?.value || 'Trung tâm Chứng nhận Hợp quy'
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function onSelectLeader(hoten) {
  form.signing_leader_name = hoten
  const found = leaders.value.find((l) => l.hoten === hoten)
  if (found && found.chucdanh) {
    const isGiamDoc = found.chucdanh.toLowerCase().includes('giám đốc') && !found.chucdanh.toLowerCase().includes('phó')
    form.signing_leader_title_gcn = isGiamDoc ? 'GIÁM ĐỐC' : 'KT. GIÁM ĐỐC\nPHÓ GIÁM ĐỐC'
    form.signing_leader_title_tbp = isGiamDoc ? 'GIÁM ĐỐC' : 'KT. GIÁM ĐỐC\nPHÓ GIÁM ĐỐC'
  }
}

const filteredCatalog = computed(() => {
  const kw = fieldSearch.value.trim().toLowerCase()
  if (!kw) return requiredFieldCatalog.value
  return requiredFieldCatalog.value
    .map((grp) => ({
      ...grp,
      fields: (grp.fields || []).filter(
        (f) => f.label.toLowerCase().includes(kw) || f.key.toLowerCase().includes(kw),
      ),
    }))
    .filter((grp) => grp.fields.length > 0)
})

function groupSelectedCount(grp) {
  const set = new Set(form.required_fields_tdnb)
  return (grp.fields || []).filter((f) => set.has(f.key)).length
}

function toggleGroupFields(grp, selectAll) {
  const keys = (grp.fields || []).map((f) => f.key)
  const set = new Set(form.required_fields_tdnb)
  for (const k of keys) {
    if (selectAll) set.add(k)
    else set.delete(k)
  }
  form.required_fields_tdnb = [...set]
}

async function saveSettings() {
  saving.value = true
  try {
    const res = await http.put('/admin/settings', {
      settings: {
        signing_leader_name: form.signing_leader_name,
        signing_leader_title_gcn: form.signing_leader_title_gcn,
        signing_leader_title_tbp: form.signing_leader_title_tbp,
        bank_account_unified: {
          bank_name: form.bank_name,
          account_name: form.bank_account_name,
          account_number: form.bank_account_number,
        },
        fee_effective_date_v2: form.fee_effective_date_v2,
        fee_sxtn_sample_price_v2: form.fee_sxtn_sample_price_v2,
        fee_vat_rate: form.fee_vat_rate,
        pt7_method_fee_mode: form.pt7_method_fee_mode,
        deadline_workdays: {
          1: form.deadline_pt1,
          3: form.deadline_pt3,
          5: form.deadline_pt5,
          7: form.deadline_pt7,
        },
        qr_api_endpoint: form.qr_api_endpoint,
        required_fields_tdnb: form.required_fields_tdnb,
        online_storage_mode: form.online_storage_mode,
        online_nas_api_url: form.online_nas_api_url,
        online_nas_base_folder: form.online_nas_base_folder,
        online_max_total_mb: form.online_max_total_mb,
        portal_public_url: form.portal_public_url,
        mail_transport: form.mail_transport,
        smtp_host: form.smtp_host,
        smtp_port: form.smtp_port,
        smtp_encryption: form.smtp_encryption,
        smtp_username: form.smtp_username,
        smtp_password: form.smtp_password,
        mail_from_address: form.mail_from_address,
        mail_from_name: form.mail_from_name,
      },
      comment_config: {
        them_y_kien: form.them_y_kien,
        sua_y_kien: form.sua_y_kien,
        xoa_y_kien: form.xoa_y_kien,
      },
    })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3000 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

async function testNas() {
  testingNas.value = true
  nasTestResult.value = null
  try {
    const res = await http.post('/admin/settings/test-nas', {
      nas_api_url: form.online_nas_api_url,
      nas_base_folder: form.online_nas_base_folder,
    })
    nasTestResult.value = { ok: true, text: res?.message || `Kết nối thành công (${res?.items_count ?? 0} mục).` }
  } catch (err) {
    nasTestResult.value = { ok: false, text: err?.message || 'Không kiểm tra được kết nối NAS.' }
  } finally {
    testingNas.value = false
  }
}

async function testEmailSend() {
  testingEmail.value = true
  emailTestResult.value = null
  try {
    const res = await http.post('/admin/settings/test-email', {
      to_email: testEmailTo.value,
    })
    emailTestResult.value = { ok: true, text: res?.message || 'Đã gửi email thử.' }
  } catch (err) {
    emailTestResult.value = { ok: false, text: err?.message || 'Không gửi được email thử.' }
  } finally {
    testingEmail.value = false
  }
}

onMounted(loadSettings)
</script>

<template>
  <div class="space-y-4 w-full">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex items-center justify-between">
      <div>
        <h2 class="text-base font-bold text-slate-800">Cấu hình Hệ thống tập trung</h2>
        <p class="text-xs text-slate-500">Quản lý tập trung các thông số vận hành, biểu phí, thời hạn và quy tắc kiểm tra dữ liệu hệ thống.</p>
      </div>
      <Button
        v-permission="'system.config.manage'"
        icon="pi pi-save"
        label="Lưu cấu hình"
        :loading="saving"
        @click="saveSettings"
      />
    </div>

    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <!-- Lãnh đạo ký -->
      <Card class="border border-slate-200 shadow-xs">
        <template #title><span class="text-sm font-bold text-slate-700">1. Thông tin Lãnh đạo ký GCN &amp; Thông báo phí</span></template>
        <template #content>
          <div class="space-y-3">
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Chọn nhanh từ danh sách lãnh đạo</label>
              <Select
                :model-value="form.signing_leader_name"
                :options="leaders"
                option-label="hoten"
                option-value="hoten"
                editable
                placeholder="Chọn hoặc nhập họ tên lãnh đạo ký"
                fluid
                @update:model-value="onSelectLeader"
              />
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Chức danh ký GCN</label>
              <InputText v-model="form.signing_leader_title_gcn" fluid />
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Chức danh ký Thông báo phí</label>
              <InputText v-model="form.signing_leader_title_tbp" fluid />
            </div>
          </div>
        </template>
      </Card>

      <!-- Tài khoản ngân hàng MSB -->
      <Card class="border border-slate-200 shadow-xs">
        <template #title><span class="text-sm font-bold text-slate-700">2. Tài khoản Ngân hàng thống nhất 3 miền</span></template>
        <template #content>
          <div class="space-y-3">
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Tên ngân hàng</label>
              <InputText v-model="form.bank_name" fluid />
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Tên chủ tài khoản</label>
              <InputText v-model="form.bank_account_name" fluid />
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Số tài khoản</label>
              <InputText v-model="form.bank_account_number" fluid />
            </div>
          </div>
        </template>
      </Card>

      <!-- Biểu phí & Thuế -->
      <Card class="border border-slate-200 shadow-xs">
        <template #title><span class="text-sm font-bold text-slate-700">3. Biểu phí, VAT &amp; Quy tắc PT7</span></template>
        <template #content>
          <div class="space-y-3">
            <div class="grid grid-cols-2 gap-3">
              <div class="flex flex-col gap-1">
                <label class="text-xs font-semibold text-slate-600">Mốc ngày áp dụng biểu phí v2</label>
                <InputText v-model="form.fee_effective_date_v2" placeholder="YYYY-MM-DD" fluid />
              </div>
              <div class="flex flex-col gap-1">
                <label class="text-xs font-semibold text-slate-600">Thuế suất VAT (%)</label>
                <InputNumber v-model="form.fee_vat_rate" :min="0" :max="100" fluid />
              </div>
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Đơn giá Phí đánh giá mẫu SXTN từ mốc v2 (VNĐ)</label>
              <InputNumber v-model="form.fee_sxtn_sample_price_v2" :min="0" fluid />
            </div>
            <div class="flex flex-col gap-1">
              <label class="text-xs font-semibold text-slate-600">Cách tính SL "Phí xem xét phương thức" PT7</label>
              <Select v-model="form.pt7_method_fee_mode" :options="pt7ModeOptions" option-label="label" option-value="value" fluid />
            </div>
          </div>
        </template>
      </Card>

      <!-- Deadline & Quyền ý kiến -->
      <Card class="border border-slate-200 shadow-xs">
        <template #title><span class="text-sm font-bold text-slate-700">4. Định mức Deadline &amp; Quyền thao tác Ý kiến</span></template>
        <template #content>
          <div class="space-y-4">
            <div>
              <div class="text-xs font-semibold text-slate-600 mb-2">Số ngày làm việc tính hạn xử lý (bỏ qua Thứ 7, Chủ nhật &amp; Ngày nghỉ Lễ/Tết)</div>
              <div class="grid grid-cols-2 gap-2">
                <div class="flex flex-col gap-1">
                  <label class="text-[11px] text-slate-500">Phương thức 3</label>
                  <InputNumber v-model="form.deadline_pt3" :min="1" :max="60" fluid />
                </div>
                <div class="flex flex-col gap-1">
                  <label class="text-[11px] text-slate-500">Phương thức 7</label>
                  <InputNumber v-model="form.deadline_pt7" :min="1" :max="60" fluid />
                </div>
              </div>
            </div>

            <div class="pt-2 border-t border-slate-100">
              <div class="text-xs font-semibold text-slate-600 mb-2">Quyền toàn cục thao tác Ý kiến</div>
              <div class="flex flex-wrap gap-4">
                <label class="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
                  <Checkbox v-model="form.them_y_kien" :binary="true" />
                  <span>Cho phép Thêm ý kiến</span>
                </label>
                <label class="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
                  <Checkbox v-model="form.sua_y_kien" :binary="true" />
                  <span>Cho phép Sửa ý kiến</span>
                </label>
                <label class="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
                  <Checkbox v-model="form.xoa_y_kien" :binary="true" />
                  <span>Cho phép Xóa ý kiến</span>
                </label>
              </div>
            </div>

            <div class="flex flex-col gap-1 pt-2 border-t border-slate-100">
              <label class="text-xs font-semibold text-slate-600">API tạo mã QR tra cứu GCN</label>
              <InputText v-model="form.qr_api_endpoint" fluid />
            </div>
          </div>
        </template>
      </Card>
    </div>

    <!-- 5. Cấu hình trường bắt buộc khác NULL và Empty khi chuyển TĐNB -->
    <Card class="border border-slate-200 shadow-xs">
      <template #title>
        <div class="flex flex-wrap items-center justify-between gap-2">
          <span class="text-sm font-bold text-slate-700">
            5. Trường thông tin bắt buộc nhập khi chuyển Thẩm định nội bộ
          </span>
          <Tag :value="`Đang chọn ${form.required_fields_tdnb.length} trường`" severity="info" />
        </div>
      </template>
      <template #content>
        <div class="space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <p class="text-slate-500">
              Hệ thống sẽ kiểm tra tự động ngay tại thời điểm NXL bấm <strong>Chuyển Thẩm định nội bộ</strong>. Nếu có bất kỳ trường nào bị NULL hoặc rỗng sẽ chặn chuyển và báo chi tiết tên trường bị thiếu.
            </p>
            <InputText v-model="fieldSearch" placeholder="Lọc nhanh tên trường thông tin..." class="w-72" />
          </div>

          <div class="space-y-3">
            <div
              v-for="grp in filteredCatalog"
              :key="grp.table"
              class="border border-slate-200 rounded-lg p-3 bg-slate-50/50 space-y-2.5"
            >
              <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 pb-2">
                <div>
                  <div class="text-slate-800 font-semibold">
                    {{ grp.group_label }}
                    <span class="text-sky-700 ml-1">({{ groupSelectedCount(grp) }}/{{ grp.fields.length }})</span>
                  </div>
                  <div v-if="grp.note" class="text-[12px] text-slate-500">{{ grp.note }}</div>
                </div>
                <div class="flex items-center gap-1.5">
                  <Button label="Chọn hết" text size="small" @click="toggleGroupFields(grp, true)" />
                  <Button label="Bỏ chọn" text severity="secondary" size="small" @click="toggleGroupFields(grp, false)" />
                </div>
              </div>

              <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-2">
                <label
                  v-for="f in grp.fields"
                  :key="f.key"
                  class="flex items-start gap-2 rounded bg-white border border-slate-200 px-2.5 py-2 cursor-pointer hover:border-sky-300"
                >
                  <Checkbox v-model="form.required_fields_tdnb" :value="f.key" class="mt-0.5" />
                  <span class="min-w-0">
                    <span class="block text-slate-800 leading-snug">{{ f.label }}</span>
                  </span>
                </label>
              </div>
            </div>
          </div>

          <div class="flex justify-end pt-1">
            <Button
              v-permission="'system.config.manage'"
              icon="pi pi-save"
              label="Lưu cấu hình"
              :loading="saving"
              @click="saveSettings"
            />
          </div>
        </div>
      </template>
    </Card>

    <!-- 6. Tiếp nhận Hồ sơ Online, Lưu trữ (Hosting / NAS) & Email SMTP -->
    <Card class="border border-slate-200 shadow-xs">
      <template #title>
        <div class="flex flex-wrap items-center justify-between gap-2">
          <span class="text-sm font-bold text-slate-700">
            6. Tiếp nhận Hồ sơ Online, Lưu trữ (Hosting / NAS) &amp; Email thông báo
          </span>
          <Tag
            :value="form.online_storage_mode === 'nas' ? 'Đang lưu tại NAS' : 'Đang lưu tại Hosting'"
            :severity="form.online_storage_mode === 'nas' ? 'warn' : 'info'"
          />
        </div>
      </template>
      <template #content>
        <div class="space-y-5">
          <div class="grid grid-cols-1 lg:grid-cols-2 gap-5">
            <!-- Kho lưu trữ hồ sơ đính kèm -->
            <div class="border border-slate-200 rounded-lg p-3.5 bg-slate-50/60 space-y-3">
              <div class="font-semibold text-slate-800 border-b border-slate-200 pb-2">
                Cấu hình lưu trữ tài liệu khách hàng gửi kèm
              </div>

              <div>
                <label class="block text-slate-700 mb-1">Nơi lưu trữ tệp đính kèm</label>
                <Select
                  v-model="form.online_storage_mode"
                  :options="storageModeOptions"
                  optionLabel="label"
                  optionValue="value"
                  fluid
                />
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div class="min-w-0">
                  <label class="block text-slate-700 mb-1">Dung lượng tối đa mỗi hồ sơ (MB)</label>
                  <InputNumber v-model="form.online_max_total_mb" :min="10" :max="500" fluid />
                </div>
                <div class="min-w-0">
                  <label class="block text-slate-700 mb-1">Địa chỉ Cổng Khách hàng (đưa vào Email)</label>
                  <InputText v-model="form.portal_public_url" fluid placeholder="https://tenmien.vn/portal/login" />
                </div>
              </div>

              <div v-if="form.online_storage_mode === 'nas'" class="space-y-3 pt-1">
                <div>
                  <label class="block text-slate-700 mb-1">Đường dẫn API NAS (apinas.php)</label>
                  <InputText v-model="form.online_nas_api_url" fluid />
                </div>
                <div>
                  <label class="block text-slate-700 mb-1">Thư mục gốc trên NAS</label>
                  <InputText v-model="form.online_nas_base_folder" fluid placeholder="/KIEMDINH/HoSoOnline" />
                </div>
                <div class="flex flex-wrap items-center gap-2">
                  <Button
                    label="Kiểm tra kết nối NAS"
                    icon="pi pi-server"
                    severity="secondary"
                    outlined
                    size="small"
                    :loading="testingNas"
                    @click="testNas"
                  />
                </div>
                <Message v-if="nasTestResult" :severity="nasTestResult.ok ? 'success' : 'error'" :closable="false">
                  {{ nasTestResult.text }}
                </Message>
              </div>
              <Message v-else severity="info" :closable="false">
                Hệ thống chỉ cho phép 5 định dạng: JPG, PNG, PDF, DOCX, XLSX (từ chối định dạng cũ &amp; tệp chứa Macro), tổng tối đa {{ form.online_max_total_mb }} MB / hồ sơ.
              </Message>
            </div>

            <!-- Email SMTP -->
            <div class="border border-slate-200 rounded-lg p-3.5 bg-slate-50/60 space-y-3">
              <div class="font-semibold text-slate-800 border-b border-slate-200 pb-2">
                Cấu hình Email gửi mật khẩu &amp; thông báo bổ sung hồ sơ
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div class="min-w-0">
                  <label class="block text-slate-700 mb-1">Phương thức gửi Email</label>
                  <Select
                    v-model="form.mail_transport"
                    :options="mailTransportOptions"
                    optionLabel="label"
                    optionValue="value"
                    fluid
                  />
                </div>
                <div class="min-w-0">
                  <label class="block text-slate-700 mb-1">Tên hiển thị người gửi</label>
                  <InputText v-model="form.mail_from_name" fluid />
                </div>
              </div>

              <div>
                <label class="block text-slate-700 mb-1">Địa chỉ Email gửi đi (From)</label>
                <InputText v-model="form.mail_from_address" type="email" fluid placeholder="noreply@donvi.vn" />
              </div>

              <div v-if="form.mail_transport === 'smtp'" class="space-y-3">
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div class="sm:col-span-2 min-w-0">
                    <label class="block text-slate-700 mb-1">Máy chủ SMTP (Host)</label>
                    <InputText v-model="form.smtp_host" fluid placeholder="smtp.gmail.com" />
                  </div>
                  <div class="min-w-0">
                    <label class="block text-slate-700 mb-1">Cổng (Port)</label>
                    <InputNumber v-model="form.smtp_port" :min="1" :max="65535" :useGrouping="false" fluid />
                  </div>
                </div>
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div class="min-w-0">
                    <label class="block text-slate-700 mb-1">Bảo mật</label>
                    <Select
                      v-model="form.smtp_encryption"
                      :options="smtpEncryptionOptions"
                      optionLabel="label"
                      optionValue="value"
                      fluid
                    />
                  </div>
                  <div class="min-w-0">
                    <label class="block text-slate-700 mb-1">Tài khoản SMTP</label>
                    <InputText v-model="form.smtp_username" fluid />
                  </div>
                  <div class="min-w-0">
                    <label class="block text-slate-700 mb-1">Mật khẩu ứng dụng SMTP</label>
                    <InputText v-model="form.smtp_password" type="password" fluid autocomplete="new-password" />
                  </div>
                </div>
              </div>

              <div class="pt-1 border-t border-slate-200 flex flex-wrap items-center gap-2">
                <InputText v-model="testEmailTo" type="email" placeholder="Nhập email để gửi thử (sau khi Lưu)..." class="flex-1 min-w-[200px]" />
                <Button
                  label="Gửi email thử"
                  icon="pi pi-send"
                  severity="secondary"
                  outlined
                  size="small"
                  :loading="testingEmail"
                  @click="testEmailSend"
                />
              </div>
              <Message v-if="emailTestResult" :severity="emailTestResult.ok ? 'success' : 'error'" :closable="false">
                {{ emailTestResult.text }}
              </Message>
            </div>
          </div>

          <div class="flex justify-end pt-1">
            <Button
              v-permission="'system.config.manage'"
              icon="pi pi-save"
              label="Lưu toàn bộ cấu hình"
              :loading="saving"
              @click="saveSettings"
            />
          </div>
        </div>
      </template>
    </Card>
  </div>
</template>
