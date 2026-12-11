<script setup>
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'
import { useAuthStore } from '@/stores/auth'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const form = reactive({
  email: '',
  password: '',
})
const errorMessage = ref('')
const submitting = ref(false)
const conflictDialog = ref(false)
const conflictInfo = ref(null)
const twoFactorRequired = ref(false)
const totpCode = ref('')
const backupRemaining = ref(0)

function backToCredentials() {
  twoFactorRequired.value = false
  totpCode.value = ''
  errorMessage.value = ''
}

async function handleLogin(options = {}) {
  errorMessage.value = ''
  if (!form.email.trim() || !form.password) {
    errorMessage.value = 'Vui lòng nhập đầy đủ email và mật khẩu.'
    return
  }
  if (twoFactorRequired.value && !totpCode.value.trim()) {
    errorMessage.value = 'Vui lòng nhập mã 6 số Google Authenticator hoặc mã dự phòng.'
    return
  }

  submitting.value = true
  try {
    await auth.login(form.email.trim(), form.password, {
      ...options,
      totpCode: totpCode.value.trim(),
    })
    conflictDialog.value = false
    const redirect = typeof route.query.redirect === 'string' && route.query.redirect.startsWith('/') && route.query.redirect !== '/'
      ? route.query.redirect
      : '/dossiers'
    await router.replace(redirect)
  } catch (err) {
    if (err?.code === '2FA_REQUIRED') {
      twoFactorRequired.value = true
      backupRemaining.value = Number(err?.details?.backup_codes_remaining || 0)
      errorMessage.value = ''
    } else if (err?.code === 'INVALID_2FA_CODE') {
      twoFactorRequired.value = true
      errorMessage.value = err.message || 'Mã xác thực 2 bước không hợp lệ.'
    } else if (err?.code === 'ACTIVE_SESSION_EXISTS') {
      conflictInfo.value = {
        message: err.message,
        ...(err.details || {}),
      }
      conflictDialog.value = true
    } else {
      errorMessage.value = err?.message || 'Đăng nhập thất bại. Vui lòng thử lại.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-gradient-to-br from-slate-900 via-slate-800 to-blue-950 p-4">
    <div class="w-full max-w-md bg-white rounded-2xl shadow-2xl overflow-hidden border border-slate-200/80">
      <div class="bg-slate-900 px-8 py-6 text-white">
        <div class="flex items-center gap-3">
          <div class="w-11 h-11 rounded-xl bg-blue-600 flex items-center justify-center font-bold text-lg shadow">
            CQ
          </div>
          <div>
            <h1 class="text-lg font-bold tracking-wide">HỆ THỐNG CNHQ</h1>
            <p class="text-xs text-slate-300">Trung tâm Đo lường Chất lượng Viễn thông (TQC)</p>
          </div>
        </div>
      </div>

      <div class="p-8">
        <h2 class="text-xl font-semibold text-slate-800 mb-1">Đăng nhập hệ thống</h2>
        <p class="text-sm text-slate-500 mb-6">Sử dụng tài khoản email cán bộ được cấp phép.</p>

        <Message v-if="errorMessage" severity="error" :closable="false" class="mb-4">
          {{ errorMessage }}
        </Message>

        <form class="space-y-4" @submit.prevent="handleLogin()">
          <template v-if="!twoFactorRequired">
            <div class="flex flex-col gap-1.5">
              <label for="email" class="text-sm font-medium text-slate-700">Email đăng nhập</label>
              <InputText
                id="email"
                v-model="form.email"
                type="email"
                placeholder="ten.canbo@tqc.gov.vn"
                autocomplete="username"
                fluid
                autofocus
              />
            </div>

            <div class="flex flex-col gap-1.5">
              <label for="password" class="text-sm font-medium text-slate-700">Mật khẩu</label>
              <Password
                input-id="password"
                v-model="form.password"
                :feedback="false"
                toggle-mask
                fluid
                input-class="w-full"
                placeholder="Nhập mật khẩu"
                autocomplete="current-password"
              />
            </div>

            <Button
              type="submit"
              label="Đăng nhập"
              icon="pi pi-sign-in"
              class="w-full !mt-6"
              :loading="submitting"
            />
          </template>

          <template v-else>
            <div class="bg-blue-50 border border-blue-200 rounded-lg p-3 text-slate-700 space-y-1">
              <div class="flex items-center gap-2 font-semibold text-blue-900">
                <i class="pi pi-shield text-blue-600" />
                <span>Xác thực 2 bước (Google Authenticator)</span>
              </div>
              <p class="text-xs text-blue-800">
                Tài khoản: <span class="font-medium">{{ form.email }}</span>
              </p>
            </div>

            <div class="flex flex-col gap-1.5">
              <label for="totpCode" class="text-sm font-medium text-slate-700">Mã xác thực 6 số (hoặc mã dự phòng 8 ký tự)</label>
              <InputText
                id="totpCode"
                v-model="totpCode"
                placeholder="VD: 123456 hoặc A1B2C3D4"
                autocomplete="one-time-code"
                inputmode="text"
                maxlength="12"
                fluid
                autofocus
                class="text-center tracking-widest font-mono text-base"
              />
              <span class="text-xs text-slate-500">
                Mở ứng dụng Google Authenticator trên điện thoại để lấy mã.
                <template v-if="backupRemaining > 0">(Còn {{ backupRemaining }} mã dự phòng)</template>
              </span>
            </div>

            <div class="flex items-center gap-2 !mt-5">
              <Button
                type="button"
                label="Quay lại"
                icon="pi pi-arrow-left"
                severity="secondary"
                outlined
                @click="backToCredentials"
              />
              <Button
                type="submit"
                label="Xác nhận & Đăng nhập"
                icon="pi pi-check"
                class="flex-1"
                :loading="submitting"
              />
            </div>
          </template>
        </form>

        <div class="mt-6 pt-4 border-t border-slate-100 text-center space-y-2 text-xs text-slate-400">
          <div>
            Dành cho doanh nghiệp?
            <router-link to="/portal/login" class="text-sky-600 hover:underline font-medium">
              Đăng nhập Cổng nộp hồ sơ Online
            </router-link>
          </div>
          <div>Phiên bản Web 4.0 — Kết nối bảo mật Session Cookie &amp; CSRF Protection</div>
        </div>
      </div>
    </div>

    <!-- Cảnh báo phiên đăng nhập đang hoạt động ở máy khác -->
    <Dialog v-model:visible="conflictDialog" modal header="Cảnh báo phiên đăng nhập khác" class="w-full max-w-lg mx-4">
      <div class="space-y-3 pt-1">
        <Message severity="warn" :closable="false">
          Tài khoản của bạn đang đăng nhập ở máy khác. Nếu là bạn, hãy bấm nút xác nhận đăng xuất ở máy kia; nếu không phải bạn, hãy chọn yêu cầu đổi mật khẩu ngay!
        </Message>
        <div v-if="conflictInfo" class="bg-slate-50 border border-slate-200 rounded p-3 text-slate-700 space-y-1">
          <div><span class="text-slate-500">IP máy đang đăng nhập:</span> {{ conflictInfo.last_login_ip || 'Không rõ' }}</div>
          <div><span class="text-slate-500">Hoạt động gần nhất:</span> {{ conflictInfo.last_activity_at || '-' }}</div>
          <div class="truncate" :title="conflictInfo.last_user_agent"><span class="text-slate-500">Trình duyệt:</span> {{ conflictInfo.last_user_agent || '-' }}</div>
        </div>
      </div>
      <template #footer>
        <div class="flex flex-wrap items-center justify-end gap-2">
          <Button label="Hủy" severity="secondary" text size="small" @click="conflictDialog = false" />
          <Button
            label="Không phải tôi — Đăng xuất máy kia & Đổi mật khẩu"
            icon="pi pi-key"
            severity="danger"
            outlined
            size="small"
            :loading="submitting"
            @click="handleLogin({ forceTakeover: true, requirePasswordChange: true })"
          />
          <Button
            label="Là tôi — Đăng xuất máy kia & Đăng nhập"
            icon="pi pi-sign-in"
            size="small"
            :loading="submitting"
            @click="handleLogin({ forceTakeover: true, requirePasswordChange: false })"
          />
        </div>
      </template>
    </Dialog>
  </div>
</template>
