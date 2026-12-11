<script setup>
import { useRoute } from 'vue-router'
import Tag from 'primevue/tag'

const route = useRoute()
</script>

<template>
  <div class="bg-white rounded-xl border border-slate-200 p-8 text-center max-w-2xl mx-auto mt-8 shadow-xs">
    <div class="w-14 h-14 rounded-full bg-blue-50 text-blue-600 mx-auto flex items-center justify-center mb-4">
      <i class="pi pi-wrench text-2xl" />
    </div>
    <Tag :value="route.meta.phase || 'Đang phát triển'" severity="info" class="mb-3" />
    <h2 class="text-xl font-bold text-slate-800">{{ route.meta.title }}</h2>
    <p class="text-sm text-slate-500 mt-2">
      Route và lớp kiểm tra phân quyền RBAC (<code class="font-mono text-slate-700">{{ route.meta.permission || 'RBAC Guard' }}</code>)
      đã được kích hoạt sẵn sàng. Giao diện nghiệp vụ chi tiết sẽ được triển khai ở {{ route.meta.phase || 'giai đoạn kế tiếp' }}.
    </p>
  </div>
</template>
