<script setup>
import { computed, ref, watch } from 'vue'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import Button from 'primevue/button'
import Message from 'primevue/message'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const props = defineProps({
  visible: { type: Boolean, default: false },
  forced: { type: Boolean, default: false },
})

const emit = defineEmits(['update:visible'])

const auth = useAuthStore()
const toast = useToast()

const dialogVisible = computed({
  get: () => props.visible,
  set: (v) => emit('update:visible', v),
})

const loading = ref(false)
const syncingClock = ref(false)
const verifying = ref(false)
const disabling = ref(false)
const errorMsg = ref('')

const statusInfo = ref({
  schema_ready: true,
  totp_enabled: false,
  totp_enabled_at: null,
  require_2fa_by_role: false,
  must_setup_2fa: false,
  backup_codes_remaining: 0,
  clock_offset_sec: 0,
  clock_synced_at: '',
  internet_reachable: false,
})

const setupData = ref(null)
const verifyCode = ref('')
const backupCodes = ref([])
const showDisableForm = ref(false)
const disablePassword = ref('')

async function loadStatus() {
  loading.value = true
  errorMsg.value = ''
  backupCodes.value = []
  verifyCode.value = ''
  showDisableForm.value = false
  disablePassword.value = ''
  try {
    const res = await http.get('/auth/2fa/status')
    statusInfo.value = res
    if (res.schema_ready && !res.totp_enabled) {
      await generateQrSetup(false)
    } else {
      setupData.value = null
    }
  } catch (err) {
    errorMsg.value = err?.message || 'Không thể tải trạng thái xác thực 2 bước.'
  } finally {
    loading.value = false
  }
}

async function generateQrSetup(forceSync = false) {
  errorMsg.value = ''
  try {
    const res = await http.post('/auth/2fa/setup', { force_sync: forceSync })
    setupData.value = res
    statusInfo.value.clock_offset_sec = res.clock_offset_sec ?? 0
    statusInfo.value.clock_synced_at = res.clock_synced_at ?? ''
    statusInfo.value.internet_reachable = Boolean(res.internet_reachable)
  } catch (err) {
    errorMsg.value = err?.message || 'Không thể tạo mã QR Google Authenticator.'
  }
}

async function handleSyncClock() {
  syncingClock.value = true
  errorMsg.value = ''
  try {
    const res = await http.post('/auth/2fa/sync-clock', {})
    statusInfo.value.clock_offset_sec = res.offset ?? 0
    statusInfo.value.clock_synced_at = res.synced_at ?? ''
    statusInfo.value.internet_reachable = Boolean(res.internet_reachable)
    toast.add({
      severity: res.internet_reachable ? 'success' : 'warn',
      summary: res.internet_reachable ? 'Đã đồng bộ giờ Internet' : 'Không kết nối được Internet',
      detail: res.internet_reachable
        ? `Độ lệch đồng hồ máy chủ: ${res.offset} giây.`
        : 'Máy chủ giữ nguyên đồng hồ hệ thống hiện tại (offset = 0 giây).',
      life: 4000,
    })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi đồng bộ giờ', detail: err?.message || '', life: 4000 })
  } finally {
    syncingClock.value = false
  }
}

async function handleEnable() {
  errorMsg.value = ''
  const code = verifyCode.value.replace(/\s+/g, '')
  if (!/^\d{6}$/.test(code)) {
    errorMsg.value = 'Vui lòng nhập đủ 6 chữ số hiển thị trên Google Authenticator.'
    return
  }

  verifying.value = true
  try {
    const res = await http.post('/auth/2fa/enable', { code })
    backupCodes.value = Array.isArray(res?.backup_codes) ? res.backup_codes : []
    statusInfo.value.totp_enabled = true
    statusInfo.value.backup_codes_remaining = Number(res?.backup_codes_remaining || backupCodes.value.length)
    setupData.value = null
    auth.mark2faEnabled()
    toast.add({
      severity: 'success',
      summary: 'Đã bật xác thực 2 bước (2FA)',
      detail: 'Hãy lưu lại 6 mã dự phòng để sử dụng khi đổi hoặc mất điện thoại.',
      life: 5000,
    })
  } catch (err) {
    errorMsg.value = err?.message || 'Mã xác thực chưa chính xác.'
  } finally {
    verifying.value = false
  }
}

async function handleDisable() {
  errorMsg.value = ''
  if (!disablePassword.value) {
    errorMsg.value = 'Vui lòng nhập mật khẩu đăng nhập để xác nhận tắt 2FA.'
    return
  }

  disabling.value = true
  try {
    await http.post('/auth/2fa/disable', { password: disablePassword.value })
    auth.mark2faDisabled()
    toast.add({
      severity: 'info',
      summary: 'Đã tắt xác thực 2 bước',
      detail: 'Tài khoản đã quay lại đăng nhập bằng mật khẩu.',
      life: 3500,
    })
    await loadStatus()
  } catch (err) {
    errorMsg.value = err?.message || 'Không thể tắt 2FA.'
  } finally {
    disabling.value = false
  }
}

async function copyText(text, label) {
  try {
    await navigator.clipboard.writeText(text)
    toast.add({ severity: 'info', summary: `Đã sao chép ${label}`, life: 2200 })
  } catch {
    toast.add({ severity: 'warn', summary: 'Không tự sao chép được', detail: 'Vui lòng bôi đen và copy thủ công.', life: 3000 })
  }
}

watch(
  () => props.visible,
  (v) => {
    if (v) {
      loadStatus()
    }
  },
  { immediate: true }
)
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    :closable="!forced || backupCodes.length > 0 || statusInfo.totp_enabled"
    :close-on-escape="!forced || backupCodes.length > 0 || statusInfo.totp_enabled"
    header="Xác thực 2 bước — Google Authenticator (2FA)"
    class="w-full max-w-xl mx-4"
  >
    <div v-if="loading" class="py-8 text-center text-slate-500">
      <i class="pi pi-spin pi-spinner text-xl mr-2" /> Đang tải cấu hình bảo mật 2FA...
    </div>

    <div v-else class="space-y-4 pt-1">
      <Message v-if="forced && !statusInfo.totp_enabled" severity="warn" :closable="false">
        Nhóm vai trò của bạn được Quản trị viên cấu hình <strong>bắt buộc bật Google Authenticator (2FA)</strong>. Vui lòng quét mã QR và xác nhận 6 số trước khi tiếp tục sử dụng hệ thống.
      </Message>

      <Message v-if="!statusInfo.schema_ready" severity="error" :closable="false">
        CSDL chưa chạy script nâng cấp 2FA (<code>08_totp_2fa.sql</code>). Vui lòng báo Quản trị viên chạy <code>php new_webapp/backend/cli/install_schema.php</code>.
      </Message>

      <Message v-if="errorMsg" severity="error" :closable="false">
        {{ errorMsg }}
      </Message>

      <!-- Màn hình hiển thị 6 mã dự phòng ngay sau khi vừa bật thành công -->
      <div v-if="backupCodes.length > 0" class="space-y-3">
        <Message severity="success" :closable="false">
          <strong>Kích hoạt Google Authenticator thành công!</strong> Dưới đây là 6 mã dự phòng dùng một lần phòng khi bạn mất hoặc đổi điện thoại (chỉ hiển thị 1 lần duy nhất).
        </Message>

        <div class="grid grid-cols-2 sm:grid-cols-3 gap-2 bg-slate-50 border border-slate-200 rounded-lg p-3">
          <div
            v-for="bc in backupCodes"
            :key="bc"
            class="bg-white border border-slate-200 rounded px-3 py-2 text-center font-mono font-semibold text-slate-800 tracking-wider"
          >
            {{ bc }}
          </div>
        </div>

        <div class="flex items-center justify-between gap-2">
          <Button
            label="Sao chép tất cả mã dự phòng"
            icon="pi pi-copy"
            severity="secondary"
            outlined
            size="small"
            @click="copyText(backupCodes.join('\n'), '6 mã dự phòng')"
          />
          <Button
            label="Tôi đã lưu, hoàn tất"
            icon="pi pi-check"
            size="small"
            @click="dialogVisible = false"
          />
        </div>
      </div>

      <!-- Đang bật 2FA -->
      <div v-else-if="statusInfo.totp_enabled && statusInfo.schema_ready" class="space-y-4">
        <div class="bg-emerald-50 border border-emerald-200 rounded-lg p-4 space-y-2">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex items-center gap-2 text-emerald-900 font-semibold">
              <i class="pi pi-verified text-emerald-600" />
              <span>Tài khoản đang được bảo vệ bởi Google Authenticator</span>
            </div>
            <Tag value="Đang bật 2FA" severity="success" />
          </div>
          <div class="text-slate-700 space-y-1">
            <div><span class="text-slate-500">Kích hoạt lúc:</span> {{ statusInfo.totp_enabled_at || '-' }}</div>
            <div>
              <span class="text-slate-500">Mã dự phòng còn lại:</span>
              <span class="font-semibold">{{ statusInfo.backup_codes_remaining }} / 6 mã</span>
            </div>
          </div>
        </div>

        <div class="bg-slate-50 border border-slate-200 rounded-lg p-3 flex flex-wrap items-center justify-between gap-2 text-slate-600">
          <div>
            <span>Chênh lệch giờ Internet máy chủ: </span>
            <span class="font-mono font-semibold text-slate-800">{{ statusInfo.clock_offset_sec }} giây</span>
            <span v-if="statusInfo.clock_synced_at" class="text-xs text-slate-500 ml-1">(đồng bộ: {{ statusInfo.clock_synced_at }})</span>
          </div>
          <Button
            label="Đồng bộ giờ Internet"
            icon="pi pi-refresh"
            size="small"
            severity="secondary"
            outlined
            :loading="syncingClock"
            @click="handleSyncClock"
          />
        </div>

        <Message v-if="statusInfo.require_2fa_by_role" severity="info" :closable="false">
          Nhóm vai trò của bạn đang bắt buộc bật 2FA nên không thể tự tắt. Nếu đổi/mất điện thoại, dùng mã dự phòng hoặc nhờ <strong>SUPER_ADMIN</strong> reset lại mã QR.
        </Message>

        <div v-else class="border-t border-slate-200 pt-3">
          <Button
            v-if="!showDisableForm"
            label="Tắt xác thực 2 bước (2FA)"
            icon="pi pi-shield"
            severity="danger"
            outlined
            size="small"
            @click="showDisableForm = true"
          />
          <form v-else class="space-y-3 bg-rose-50/60 border border-rose-200 rounded-lg p-3" @submit.prevent="handleDisable">
            <div class="text-rose-900 font-semibold">Xác nhận tắt xác thực 2 bước</div>
            <div class="flex flex-col gap-1">
              <label class="text-slate-700">Nhập mật khẩu đăng nhập hiện tại</label>
              <Password
                v-model="disablePassword"
                :feedback="false"
                toggle-mask
                fluid
                input-class="w-full"
                placeholder="Mật khẩu hiện tại"
              />
            </div>
            <div class="flex justify-end gap-2">
              <Button label="Hủy" severity="secondary" text size="small" @click="showDisableForm = false" />
              <Button type="submit" label="Xác nhận tắt 2FA" severity="danger" size="small" :loading="disabling" />
            </div>
          </form>
        </div>
      </div>

      <!-- Chưa bật 2FA: hiển thị QR setup -->
      <div v-else-if="statusInfo.schema_ready && setupData" class="space-y-4">
        <div class="grid grid-cols-1 md:grid-cols-12 gap-4 items-center bg-slate-50 border border-slate-200 rounded-lg p-4">
          <div class="md:col-span-5 flex flex-col items-center gap-2">
            <img
              v-if="setupData.qr_data_url"
              :src="setupData.qr_data_url"
              alt="QR Google Authenticator"
              class="w-44 h-44 rounded-lg border border-slate-200 bg-white p-1.5 shadow-sm object-contain"
            />
            <Button
              label="Tạo lại mã QR khác"
              icon="pi pi-refresh"
              text
              size="small"
              @click="generateQrSetup(true)"
            />
          </div>
          <div class="md:col-span-7 space-y-2.5 text-slate-700">
            <div class="font-semibold text-slate-900">Hướng dẫn cài đặt nhanh (3 bước):</div>
            <ol class="list-decimal list-inside space-y-1 text-slate-600">
              <li>Cài ứng dụng <strong>Google Authenticator</strong> trên điện thoại (iOS / Android).</li>
              <li>Mở ứng dụng, chọn dấu <strong>+</strong> &rarr; <strong>Quét mã QR</strong> bên cạnh.</li>
              <li>Nhập dãy <strong>6 chữ số</strong> đang hiển thị vào ô bên dưới để kích hoạt.</li>
            </ol>

            <div class="pt-1">
              <div class="text-xs text-slate-500 mb-1">Hoặc nhập thủ công khóa bí mật (Base32):</div>
              <div class="flex items-center gap-1.5">
                <code class="flex-1 bg-white border border-slate-200 rounded px-2.5 py-1.5 font-mono text-xs text-slate-800 break-all">
                  {{ setupData.secret }}
                </code>
                <Button
                  icon="pi pi-copy"
                  severity="secondary"
                  outlined
                  size="small"
                  title="Sao chép khóa bí mật"
                  @click="copyText(setupData.secret, 'khóa bí mật')"
                />
              </div>
            </div>
          </div>
        </div>

        <div class="bg-slate-50 border border-slate-200 rounded-lg px-3 py-2 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-600">
          <span>
            Đồng bộ giờ Internet:
            <strong class="text-slate-800">{{ statusInfo.internet_reachable ? 'Đã đồng bộ' : 'Chế độ offline' }}</strong>
            (lệch {{ statusInfo.clock_offset_sec }}s)
          </span>
          <Button
            label="Đồng bộ giờ Internet"
            icon="pi pi-clock"
            text
            size="small"
            class="!py-0.5 !px-2"
            :loading="syncingClock"
            @click="handleSyncClock"
          />
        </div>

        <form class="flex flex-col sm:flex-row sm:items-end gap-3" @submit.prevent="handleEnable">
          <div class="flex-1 flex flex-col gap-1">
            <label for="setupTotpCode" class="font-medium text-slate-700">Mã xác thực 6 số từ điện thoại *</label>
            <InputText
              id="setupTotpCode"
              v-model="verifyCode"
              placeholder="VD: 123456"
              inputmode="numeric"
              maxlength="8"
              fluid
              class="font-mono tracking-widest text-center text-base"
            />
          </div>
          <Button
            type="submit"
            label="Xác nhận & Bật 2FA"
            icon="pi pi-shield"
            :loading="verifying"
          />
        </form>
      </div>
    </div>
  </Dialog>
</template>
