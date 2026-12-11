<script setup>
import { reactive, ref, watch } from 'vue'
import Dialog from 'primevue/dialog'
import Password from 'primevue/password'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useAuthStore } from '@/stores/auth'

const props = defineProps({
  visible: { type: Boolean, default: false },
  forced: { type: Boolean, default: false },
})

const emit = defineEmits(['update:visible', 'changed'])

const auth = useAuthStore()
const toast = useToast()

const form = reactive({
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
})
const errorMessage = ref('')
const submitting = ref(false)

watch(
  () => props.visible,
  (open) => {
    if (open) {
      form.currentPassword = ''
      form.newPassword = ''
      form.confirmPassword = ''
      errorMessage.value = ''
    }
  }
)

function closeDialog() {
  if (props.forced) return
  emit('update:visible', false)
}

async function handleSubmit() {
  errorMessage.value = ''

  if (!form.currentPassword || !form.newPassword || !form.confirmPassword) {
    errorMessage.value = 'Vui lòng nhập đầy đủ các trường mật khẩu.'
    return
  }
  if (form.newPassword.length < 6) {
    errorMessage.value = 'Mật khẩu mới phải có ít nhất 6 ký tự.'
    return
  }
  if (form.newPassword !== form.confirmPassword) {
    errorMessage.value = 'Xác nhận mật khẩu mới không khớp.'
    return
  }

  submitting.value = true
  try {
    await auth.changePassword(form.currentPassword, form.newPassword, form.confirmPassword)
    toast.add({
      severity: 'success',
      summary: 'Thành công',
      detail: 'Đã cập nhật mật khẩu mới.',
      life: 3500,
    })
    emit('changed')
    emit('update:visible', false)
  } catch (err) {
    errorMessage.value = err?.message || 'Không thể đổi mật khẩu.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    :closable="!forced"
    :dismissable-mask="!forced"
    :close-on-escape="!forced"
    :header="forced ? 'Yêu cầu đổi mật khẩu mặc định' : 'Đổi mật khẩu tài khoản'"
    class="w-full max-w-md mx-4"
    @update:visible="(val) => !forced && emit('update:visible', val)"
  >
    <div class="space-y-4 pt-1">
      <Message v-if="forced" severity="warn" :closable="false">
        Tài khoản đang sử dụng mật khẩu mặc định. Vui lòng đổi sang mật khẩu cá nhân để tiếp tục sử dụng hệ thống.
      </Message>

      <Message v-if="errorMessage" severity="error" :closable="false">
        {{ errorMessage }}
      </Message>

      <form class="space-y-4" @submit.prevent="handleSubmit">
        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Mật khẩu hiện tại</label>
          <Password
            v-model="form.currentPassword"
            :feedback="false"
            toggle-mask
            fluid
            input-class="w-full"
            placeholder="Nhập mật khẩu hiện tại"
            autocomplete="current-password"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Mật khẩu mới</label>
          <Password
            v-model="form.newPassword"
            :feedback="true"
            toggle-mask
            fluid
            input-class="w-full"
            placeholder="Ít nhất 6 ký tự (khác mật khẩu mặc định)"
            autocomplete="new-password"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Xác nhận mật khẩu mới</label>
          <Password
            v-model="form.confirmPassword"
            :feedback="false"
            toggle-mask
            fluid
            input-class="w-full"
            placeholder="Nhập lại mật khẩu mới"
            autocomplete="new-password"
          />
        </div>

        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button
            v-if="!forced"
            type="button"
            label="Hủy"
            severity="secondary"
            text
            @click="closeDialog"
          />
          <Button
            type="submit"
            label="Cập nhật mật khẩu"
            icon="pi pi-key"
            :loading="submitting"
          />
        </div>
      </form>
    </div>
  </Dialog>
</template>
