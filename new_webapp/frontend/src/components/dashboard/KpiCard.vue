<script setup>
import { computed } from 'vue'

const props = defineProps({
  title: { type: String, required: true },
  icon: { type: String, default: 'pi pi-chart-bar' },
  tone: { type: String, default: 'sky' },
  clickable: { type: Boolean, default: true },
})
defineEmits(['click'])

const TONES = {
  sky: 'bg-sky-50 text-sky-600',
  amber: 'bg-amber-50 text-amber-600',
  rose: 'bg-rose-50 text-rose-600',
  emerald: 'bg-emerald-50 text-emerald-600',
  violet: 'bg-violet-50 text-violet-600',
}
const toneClass = computed(() => TONES[props.tone] || TONES.sky)
</script>

<template>
  <div
    class="bg-white border border-slate-200 rounded-xl p-4 flex flex-col gap-2.5 shadow-xs transition"
    :class="clickable ? 'cursor-pointer hover:border-sky-300 hover:shadow-sm' : ''"
    @click="clickable && $emit('click')"
  >
    <div class="flex items-center justify-between gap-2">
      <span class="text-slate-500">{{ title }}</span>
      <span class="w-8 h-8 rounded-lg inline-flex items-center justify-center" :class="toneClass">
        <i :class="icon" />
      </span>
    </div>
    <slot />
  </div>
</template>
