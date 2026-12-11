import { useAuthStore } from '@/stores/auth'

/**
 * Custom directive `v-permission` ẩn phần tử UI khi người dùng không đủ quyền.
 *
 * Cách dùng:
 *   v-permission="'dossier.create'"
 *   v-permission="['dossier.assign', 'transfer.approve']"        (mặc định: cần ít nhất 1 quyền)
 *   v-permission.all="['dossier.edit_detail', 'fee.edit']"       (modifier .all: cần đủ tất cả)
 */
function evaluatePermission(el, binding) {
  const auth = useAuthStore()
  const value = binding.value

  let allowed = true
  if (typeof value === 'string' && value.trim() !== '') {
    allowed = auth.can(value.trim())
  } else if (Array.isArray(value)) {
    allowed = binding.modifiers?.all ? auth.canAll(value) : auth.canAny(value)
  }

  if (!allowed) {
    if (el.dataset.prevDisplay === undefined) {
      el.dataset.prevDisplay = el.style.display || ''
    }
    el.style.display = 'none'
    el.setAttribute('aria-hidden', 'true')
  } else if (el.dataset.prevDisplay !== undefined) {
    el.style.display = el.dataset.prevDisplay
    el.removeAttribute('aria-hidden')
  }
}

export const vPermission = {
  mounted(el, binding) {
    evaluatePermission(el, binding)
  },
  updated(el, binding) {
    evaluatePermission(el, binding)
  },
}
