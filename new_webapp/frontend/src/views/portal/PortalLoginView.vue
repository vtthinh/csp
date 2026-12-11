<script setup>
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { usePortalAuthStore } from '@/stores/portalAuth'

const route = useRoute()
const router = useRouter()
const portalAuth = usePortalAuthStore()

const form = reactive({
  username: '',
  password: '',
})
const errorMessage = ref('')
const submitting = ref(false)

async function handleLogin() {
  errorMessage.value = ''
  if (!form.username.trim() || !form.password) {
    errorMessage.value = 'Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu.'
    return
  }

  submitting.value = true
  try {
    await portalAuth.login(form.username.trim(), form.password)
    const redirect = typeof route.query.redirect === 'string' && route.query.redirect.startsWith('/portal')
      ? route.query.redirect
      : '/portal'
    await router.replace(redirect)
  } catch (err) {
    errorMessage.value = err?.message || 'Đăng nhập thất bại. Vui lòng thử lại.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-gradient-to-br from-sky-950 via-slate-900 to-teal-950 p-4">
    <div class="w-full max-w-md bg-white rounded-2xl shadow-2xl overflow-hidden border border-slate-200">
      <div class="bg-sky-900 px-8 py-6 text-white">
        <div class="flex items-center gap-3">
          <div class="w-11 h-11 rounded-xl bg-teal-500 flex items-center justify-center font-bold text-base shadow">
            TQC
          </div>
          <div>
            <h1 class="text-base font-bold tracking-wide">CỔNG KHÁCH HÀNG — CNHQ</h1>
            <p class="text-xs text-sky-200">Nộp hồ sơ Chứng nhận Hợp quy trực tuyến</p>
          </div>
        </div>
      </div>

      <div class="p-8">
        <h2 class="text-lg font-semibold text-slate-800 mb-1">Đăng nhập Doanh nghiệp</h2>
        <p class="text-slate-500 mb-6">
          Sử dụng tên đăng nhập và mật khẩu được Trung tâm Đo lường Chất lượng Viễn thông (TQC) cấp qua email.
        </p>

        <Message v-if="errorMessage" severity="error" :closable="false" class="mb-4">
          {{ errorMessage }}
        </Message>

        <form class="space-y-4" @submit.prevent="handleLogin">
          <div class="flex flex-col gap-1.5">
            <label for="portalUsername" class="font-medium text-slate-700">Tên đăng nhập (Email)</label>
            <InputText
              id="portalUsername"
              v-model="form.username"
              placeholder="email@doanhnghiep.vn"
              autocomplete="username"
              fluid
              autofocus
            />
          </div>

          <div class="flex flex-col gap-1.5">
            <label for="portalPassword" class="font-medium text-slate-700">Mật khẩu</label>
            <Password
              input-id="portalPassword"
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
            label="Đăng nhập Cổng Khách hàng"
            icon="pi pi-sign-in"
            class="w-full !mt-5"
            :loading="submitting"
          />
        </form>

        <div class="mt-6 pt-4 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
          <span>Hỗ trợ: Phòng Chứng nhận TQC</span>
          <router-link to="/login" class="text-sky-700 hover:underline">Đăng nhập Cán bộ nội bộ &rarr;</router-link>
        </div>
      </div>
    </div>
  </div>
</template>
