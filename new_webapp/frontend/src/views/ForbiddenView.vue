<script setup>
import Button from 'primevue/button'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-slate-50 p-4">
    <div class="max-w-md w-full bg-white rounded-2xl border border-slate-200 shadow-sm p-8 text-center">
      <div class="w-16 h-16 rounded-full bg-red-50 text-red-600 mx-auto flex items-center justify-center mb-4">
        <i class="pi pi-ban text-3xl" />
      </div>
      <div class="text-sm font-bold tracking-widest text-red-600 uppercase">Lỗi 403</div>
      <h1 class="text-2xl font-bold text-slate-800 mt-1">Không có quyền truy cập</h1>
      <p class="text-sm text-slate-500 mt-2">
        Tài khoản của bạn không được cấp quyền truy cập chức năng này. Vui lòng liên hệ Quản trị hệ thống nếu cần bổ sung phân quyền.
      </p>
      <div
        v-if="route.query.required"
        class="mt-4 px-3 py-2 bg-slate-50 border border-slate-200 rounded-lg text-xs text-slate-600 font-mono"
      >
        Quyền yêu cầu: {{ route.query.required }}
      </div>
      <div class="mt-6 flex justify-center gap-2">
        <Button label="Quay lại" icon="pi pi-arrow-left" severity="secondary" outlined @click="router.back()" />
        <Button label="Về trang chủ" icon="pi pi-home" @click="router.push('/')" />
      </div>
    </div>
  </div>
</template>
