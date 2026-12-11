import { defineStore } from 'pinia'
import { ref } from 'vue'
import { http } from '@/api/http'

export const useNotificationStore = defineStore('notifications', () => {
  const items = ref([])
  const unreadCount = ref(0)
  const unreadByCategory = ref({ dossier: 0, approval: 0, transfer: 0, system: 0 })
  const latestId = ref(0)
  const initialized = ref(false)
  const loading = ref(false)

  async function fetchNotifications({ silent = true, onNewItems = null } = {}) {
    if (!silent) loading.value = true
    try {
      const params = {
        limit: 30,
        silent_check: '1',
      }
      if (initialized.value && latestId.value > 0) {
        params.after_id = latestId.value
      }
      const data = await http.get('/notifications', { params, silent: true })
      items.value = data?.items || []
      unreadCount.value = Number(data?.unread_count || 0)
      unreadByCategory.value = {
        dossier: Number(data?.unread_by_category?.dossier || 0),
        approval: Number(data?.unread_by_category?.approval || 0),
        transfer: Number(data?.unread_by_category?.transfer || 0),
        system: Number(data?.unread_by_category?.system || 0),
      }
      const nextLatest = Number(data?.latest_id || 0)
      if (initialized.value && Array.isArray(data?.new_items) && data.new_items.length > 0 && typeof onNewItems === 'function') {
        onNewItems(data.new_items)
      }
      if (nextLatest > latestId.value) {
        latestId.value = nextLatest
      }
      initialized.value = true
    } catch {
      // Bỏ qua lỗi mạng khi polling ngầm
    } finally {
      if (!silent) loading.value = false
    }
  }

  async function markRead(id) {
    try {
      await http.post(`/notifications/${id}/read`, {})
      const target = items.value.find((x) => x.id === id)
      if (target && !target.is_read) {
        target.is_read = true
        unreadCount.value = Math.max(0, unreadCount.value - 1)
        const cat = target.category || 'dossier'
        if (unreadByCategory.value[cat] > 0) {
          unreadByCategory.value[cat] -= 1
        }
      }
    } catch {
      // ignore
    }
  }

  async function markAllRead() {
    try {
      await http.post('/notifications/read-all', {})
      items.value.forEach((x) => {
        x.is_read = true
      })
      unreadCount.value = 0
      unreadByCategory.value = { dossier: 0, approval: 0, transfer: 0, system: 0 }
    } catch {
      // ignore
    }
  }

  function reset() {
    items.value = []
    unreadCount.value = 0
    unreadByCategory.value = { dossier: 0, approval: 0, transfer: 0, system: 0 }
    latestId.value = 0
    initialized.value = false
  }

  return {
    items,
    unreadCount,
    unreadByCategory,
    latestId,
    initialized,
    loading,
    fetchNotifications,
    markRead,
    markAllRead,
    reset,
  }
})
