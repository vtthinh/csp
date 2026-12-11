import { createApp } from 'vue'
import { createPinia } from 'pinia'
import PrimeVue from 'primevue/config'
import Aura from '@primeuix/themes/aura'
import ToastService from 'primevue/toastservice'
import ConfirmationService from 'primevue/confirmationservice'

import App from './App.vue'
import router from './router'
import { useAuthStore } from '@/stores/auth'
import { usePortalAuthStore } from '@/stores/portalAuth'
import { configureHttpClient } from '@/api/http'
import { vPermission } from '@/directives/permission'
import './assets/main.css'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)
app.use(PrimeVue, {
  theme: {
    preset: Aura,
    options: {
      darkModeSelector: false,
    },
  },
})
app.use(ToastService)
app.use(ConfirmationService)
app.directive('permission', vPermission)

// Kết nối HTTP client với authStore & xử lý tập trung 401/403/409
const authStore = useAuthStore(pinia)
const portalAuthStore = usePortalAuthStore(pinia)
configureHttpClient({
  getCsrfToken: () => authStore.csrfToken,
  getPortalCsrfToken: () => portalAuthStore.csrfToken,
  onUnauthorized: (_err, path) => {
    if (path !== '/auth/login' && path !== '/auth/me') {
      authStore.clearSession()
      if (router.currentRoute.value.name !== 'login') {
        router.replace({
          name: 'login',
          query: { redirect: router.currentRoute.value.fullPath },
        })
      }
    }
  },
  onPortalUnauthorized: (_err, path) => {
    if (path !== '/portal/auth/login' && path !== '/portal/auth/me') {
      portalAuthStore.clearSession()
      if (router.currentRoute.value.name !== 'portal-login') {
        router.replace({
          name: 'portal-login',
          query: { redirect: router.currentRoute.value.fullPath },
        })
      }
    }
  },
  onForbidden: (err) => {
    app.config.globalProperties.$toast?.add({
      severity: 'error',
      summary: 'Không đủ quyền (403)',
      detail: err.message || 'Bạn không có quyền thực hiện thao tác này.',
      life: 4000,
    })
  },
  onConflict: (err) => {
    app.config.globalProperties.$toast?.add({
      severity: 'warn',
      summary: 'Xung đột trạng thái (409)',
      detail: err.message || 'Dữ liệu đã thay đổi bởi người khác. Vui lòng tải lại trang.',
      life: 5000,
    })
  },
})

app.mount('#app')
