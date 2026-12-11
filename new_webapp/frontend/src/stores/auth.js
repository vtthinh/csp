import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { http } from '@/api/http'

export const useAuthStore = defineStore('auth', () => {
  const user = ref(null)
  const roles = ref([])
  const permissions = ref([])
  const dataScope = ref('OWN')
  const allowedRegions = ref([])
  const csrfToken = ref('')
  const config = ref({
    comments: { them_y_kien: true, sua_y_kien: false, xoa_y_kien: false },
    active_methods: ['3', '7'],
  })
  const initialized = ref(false)
  const loading = ref(false)

  const isAuthenticated = computed(() => Boolean(user.value && user.value.id))
  const isSuperAdmin = computed(() => roles.value.includes('SUPER_ADMIN'))
  const mustChangePassword = computed(() => Boolean(user.value?.must_change_password))
  const totpEnabled = computed(() => Boolean(user.value?.totp_enabled))
  const require2faByRole = computed(() => Boolean(user.value?.require_2fa_by_role))
  const mustSetup2fa = computed(() => Boolean(user.value?.must_setup_2fa))
  const permissionSet = computed(() => new Set(permissions.value))

  function applySessionPayload(payload) {
    user.value = payload?.user || null
    roles.value = Array.isArray(payload?.roles) ? payload.roles : []
    permissions.value = Array.isArray(payload?.permissions) ? payload.permissions : []
    dataScope.value = payload?.data_scope || 'OWN'
    allowedRegions.value = Array.isArray(payload?.allowed_regions) ? payload.allowed_regions : []
    csrfToken.value = payload?.csrf_token || ''
    if (payload?.config) {
      config.value = payload.config
    }
  }

  function clearSession() {
    user.value = null
    roles.value = []
    permissions.value = []
    dataScope.value = 'OWN'
    allowedRegions.value = []
    csrfToken.value = ''
  }

  async function fetchMe(force = false) {
    if (initialized.value && !force) {
      return isAuthenticated.value
    }
    loading.value = true
    try {
      const data = await http.get('/auth/me', { silent: true })
      applySessionPayload(data)
      return true
    } catch {
      clearSession()
      return false
    } finally {
      initialized.value = true
      loading.value = false
    }
  }

  async function login(email, password, options = {}) {
    loading.value = true
    try {
      const data = await http.post(
        '/auth/login',
        {
          email,
          password,
          totp_code: options.totpCode || '',
          force_takeover: Boolean(options.forceTakeover),
          require_password_change: Boolean(options.requirePasswordChange),
        },
        { silent: true },
      )
      applySessionPayload(data)
      initialized.value = true
      return data
    } finally {
      loading.value = false
    }
  }

  async function logout() {
    try {
      if (isAuthenticated.value) {
        await http.post('/auth/logout', {}, { silent: true })
      }
    } finally {
      clearSession()
    }
  }

  async function changePassword(currentPassword, newPassword, confirmPassword) {
    await http.post('/auth/change-password', {
      current_password: currentPassword,
      new_password: newPassword,
      confirm_password: confirmPassword,
    })
    if (user.value) {
      user.value = { ...user.value, must_change_password: false }
    }
  }

  function mark2faEnabled() {
    if (user.value) {
      user.value = { ...user.value, totp_enabled: true, must_setup_2fa: false }
    }
  }

  function mark2faDisabled() {
    if (user.value) {
      user.value = {
        ...user.value,
        totp_enabled: false,
        must_setup_2fa: Boolean(user.value.require_2fa_by_role),
      }
    }
  }

  function can(permissionCode) {
    if (!isAuthenticated.value) return false
    if (isSuperAdmin.value) return true
    return permissionSet.value.has(permissionCode)
  }

  function canAny(codes = []) {
    if (!codes || codes.length === 0) return true
    if (!isAuthenticated.value) return false
    if (isSuperAdmin.value) return true
    return codes.some((code) => permissionSet.value.has(code))
  }

  function canAll(codes = []) {
    if (!codes || codes.length === 0) return true
    if (!isAuthenticated.value) return false
    if (isSuperAdmin.value) return true
    return codes.every((code) => permissionSet.value.has(code))
  }

  function hasRole(roleCode) {
    return roles.value.includes(roleCode)
  }

  return {
    user,
    roles,
    permissions,
    dataScope,
    allowedRegions,
    csrfToken,
    config,
    initialized,
    loading,
    isAuthenticated,
    isSuperAdmin,
    mustChangePassword,
    totpEnabled,
    require2faByRole,
    mustSetup2fa,
    fetchMe,
    login,
    logout,
    changePassword,
    mark2faEnabled,
    mark2faDisabled,
    clearSession,
    can,
    canAny,
    canAll,
    hasRole,
  }
})
