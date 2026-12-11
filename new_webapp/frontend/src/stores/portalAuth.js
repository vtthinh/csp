import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { http } from '@/api/http'

export const usePortalAuthStore = defineStore('portalAuth', () => {
  const enterprise = ref(null)
  const csrfToken = ref('')
  const config = ref({
    allowed_extensions: ['jpg', 'png', 'pdf', 'docx', 'xlsx'],
    max_total_bytes: 150 * 1024 * 1024,
  })
  const initialized = ref(false)
  const loading = ref(false)

  const isAuthenticated = computed(() => Boolean(enterprise.value && enterprise.value.id))
  const mustChangePassword = computed(() => Boolean(enterprise.value?.portal_must_change_password))

  function applySession(payload) {
    enterprise.value = payload?.enterprise || null
    csrfToken.value = payload?.csrf_token || ''
    if (payload?.config) {
      config.value = payload.config
    }
  }

  function clearSession() {
    enterprise.value = null
    csrfToken.value = ''
  }

  async function fetchMe(force = false) {
    if (initialized.value && !force) {
      return isAuthenticated.value
    }
    loading.value = true
    try {
      const data = await http.get('/portal/auth/me', { silent: true })
      applySession(data)
      return true
    } catch {
      clearSession()
      return false
    } finally {
      initialized.value = true
      loading.value = false
    }
  }

  async function login(username, password) {
    loading.value = true
    try {
      const data = await http.post('/portal/auth/login', { username, password }, { silent: true })
      applySession(data)
      initialized.value = true
      return data
    } finally {
      loading.value = false
    }
  }

  async function logout() {
    try {
      if (isAuthenticated.value) {
        await http.post('/portal/auth/logout', {}, { silent: true })
      }
    } finally {
      clearSession()
    }
  }

  async function changePassword(currentPassword, newPassword, confirmPassword) {
    await http.post('/portal/auth/change-password', {
      current_password: currentPassword,
      new_password: newPassword,
      confirm_password: confirmPassword,
    })
    if (enterprise.value) {
      enterprise.value = { ...enterprise.value, portal_must_change_password: false }
    }
  }

  return {
    enterprise,
    csrfToken,
    config,
    initialized,
    loading,
    isAuthenticated,
    mustChangePassword,
    fetchMe,
    login,
    logout,
    changePassword,
    clearSession,
  }
})
