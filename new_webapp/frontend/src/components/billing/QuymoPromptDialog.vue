<script setup>
import { ref, watch } from 'vue'
import Dialog from 'primevue/dialog'
import Select from 'primevue/select'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const props = defineProps({
  visible: { type: Boolean, default: false },
  dossier: { type: Object, required: true },
  quymoOptions: { type: Array, default: () => [] },
  reasonMessage: { type: String, default: '' },
})

const emit = defineEmits(['update:visible', 'saved'])
const toast = useToast()

const selectedQuymo = ref('')
const saving = ref(false)

watch(
  () => props.visible,
  (open) => {
    if (open) {
      selectedQuymo.value = props.dossier?.quymo || ''
    }
  },
)

function close() {
  emit('update:visible', false)
}

async function saveAndContinue() {
  if (!selectedQuymo.value) {
    toast.add({ severity: 'warn', summary: 'Chưa chọn quy mô', detail: 'Vui lòng chọn bậc quy mô nhân sự doanh nghiệp.', life: 3500 })
    return
  }
  saving.value = true
  try {
    await http.put(`/dossiers/${props.dossier.id}`, {
      don_vi_de_nghi_cnhq_vn: props.dossier.don_vi_de_nghi_cnhq_vn,
      quymo: selectedQuymo.value,
    })
    toast.add({
      severity: 'success',
      summary: 'Đã lưu Quy mô doanh nghiệp',
      detail: `Đã cập nhật quy mô "${selectedQuymo.value}" cho hồ sơ & danh mục doanh nghiệp.`,
      life: 3500,
    })
    emit('update:visible', false)
    emit('saved', selectedQuymo.value)
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Không lưu được quy mô', detail: err.message, life: 4500 })
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    header="Nhập Quy mô nhân sự doanh nghiệp (PT3 không ISO)"
    class="w-full max-w-lg mx-4"
    @update:visible="(v) => emit('update:visible', v)"
  >
    <div class="space-y-3 pt-1">
      <Message severity="warn" :closable="false">
        {{ reasonMessage || 'Hồ sơ Phương thức 3 không có chứng chỉ ISO: vui lòng chọn Quy mô nhân sự doanh nghiệp để hệ thống tự động tính phí.' }}
      </Message>

      <div class="bg-slate-50 border border-slate-200 rounded p-2.5 text-slate-700">
        <div class="text-slate-500">Doanh nghiệp đề nghị CNHQ:</div>
        <div class="text-slate-900">{{ dossier?.don_vi_de_nghi_cnhq_vn || '-' }}</div>
      </div>

      <div class="space-y-1">
        <label class="block text-slate-700">Quy mô nhân sự doanh nghiệp *</label>
        <Select
          v-model="selectedQuymo"
          :options="quymoOptions"
          :option-label="(o) => `${o.quymo} nhân sự (${Number(o.dongia || 0) > 0 ? Number(o.dongia).toLocaleString('vi-VN') + ' đ' : 'Thỏa thuận'})`"
          option-value="quymo"
          placeholder="Chọn bậc quy mô nhân sự..."
          fluid
        />
      </div>
    </div>

    <template #footer>
      <Button label="Hủy" severity="secondary" text size="small" @click="close" />
      <Button
        label="Lưu Quy mô & Tiếp tục"
        icon="pi pi-check"
        size="small"
        :loading="saving"
        :disabled="!selectedQuymo"
        @click="saveAndContinue"
      />
    </template>
  </Dialog>
</template>
