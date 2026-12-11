import { computed } from 'vue'
import { useAuthStore } from '@/stores/auth'

/**
 * Composable kiểm tra phân quyền reactive trên các component Vue 3.
 */
export function usePermission() {
  const auth = useAuthStore()

  const can = (permission) => auth.can(permission)
  const canAny = (permissions) => auth.canAny(permissions)
  const canAll = (permissions) => auth.canAll(permissions)
  const hasRole = (role) => auth.hasRole(role)
  const isSuperAdmin = computed(() => auth.isSuperAdmin)
  const dataScope = computed(() => auth.dataScope)

  return {
    can,
    canAny,
    canAll,
    hasRole,
    isSuperAdmin,
    dataScope,
  }
}
