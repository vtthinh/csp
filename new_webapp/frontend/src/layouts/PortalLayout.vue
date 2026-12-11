<script setup>
import { reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'
import Password from 'primevue/password'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'
import { usePortalAuthStore } from '@/stores/portalAuth'
import FeedbackDialog from '@/components/FeedbackDialog.vue'

const router = useRouter()
const toast = useToast()
const portalAuth = usePortalAuthStore()

const showChangePass = ref(false)
const showFeedbackDialog = ref(false)
const savingPass = ref(false)
const passError = ref('')
const passForm = reactive({
  current_password: '',
  new_password: '',
  confirm_password: '',
})

watch(
  () => portalAuth.mustChangePassword,
  (must) => {
    if (must) {
      showChangePass.value = true
    }
  },
  { immediate: true }
)

async function submitChangePassword() {
  passError.value = ''
  if (!passForm.current_password || !passForm.new_password || !passForm.confirm_password) {
    passError.value = 'Vui lòng nhập đầy đủ các trường mật khẩu.'
    return
  }
  if (passForm.new_password !== passForm.confirm_password) {
    passError.value = 'Xác nhận mật khẩu mới không khớp.'
    return
  }
  if (passForm.new_password.length < 6) {
    passError.value = 'Mật khẩu mới phải có ít nhất 6 ký tự.'
    return
  }

  savingPass.value = true
  try {
    await portalAuth.changePassword(passForm.current_password, passForm.new_password, passForm.confirm_password)
    showChangePass.value = false
    passForm.current_password = ''
    passForm.new_password = ''
    passForm.confirm_password = ''
    toast.add({ severity: 'success', summary: 'Đổi mật khẩu thành công', detail: 'Bạn có thể nộp hồ sơ trực tuyến ngay bây giờ.', life: 3500 })
  } catch (err) {
    passError.value = err?.message || 'Không thể đổi mật khẩu.'
  } finally {
    savingPass.value = false
  }
}

async function handleLogout() {
  await portalAuth.logout()
  await router.replace('/portal/login')
}
</script>

<template>
  <div class="min-h-screen bg-slate-50 flex flex-col">
    <header class="h-14 sticky top-0 z-20 bg-sky-900 text-white px-4 lg:px-6 flex items-center justify-between gap-4 shadow">
      <div class="flex items-center gap-3 min-w-0">
        <router-link to="/portal" class="flex items-center gap-2.5 text-white hover:text-sky-100">
          <div class="w-8 h-8 rounded-lg bg-teal-500 flex items-center justify-center font-bold text-xs">TQC</div>
          <span class="font-semibold text-sm truncate">CỔNG NỘP HỒ SƠ CNHQ TRỰC TUYẾN</span>
        </router-link>
      </div>

      <div class="flex items-center gap-2.5 shrink-0">
        <div class="hidden md:flex items-center gap-2 text-[13px]">
          <span class="max-w-[280px] truncate" :title="portalAuth.enterprise?.don_vi_de_nghi_cnhq_vn">
            {{ portalAuth.enterprise?.don_vi_de_nghi_cnhq_vn }}
          </span>
          <Tag
            v-if="portalAuth.enterprise?.maquanly"
            :value="`CODE: ${portalAuth.enterprise.maquanly}`"
            severity="success"
            class="!py-0.5 !px-2"
          />
        </div>
        <Button
          icon="pi pi-flag"
          label="Góp ý / Báo lỗi"
          severity="warn"
          size="small"
          class="hidden sm:inline-flex"
          title="Gửi phản hồi hoặc báo lỗi cho Quản trị viên"
          @click="showFeedbackDialog = true"
        />
        <Button
          icon="pi pi-flag"
          severity="warn"
          text
          rounded
          class="sm:hidden"
          title="Góp ý / Báo lỗi"
          @click="showFeedbackDialog = true"
        />
        <Button
          icon="pi pi-key"
          severity="contrast"
          text
          rounded
          title="Đổi mật khẩu"
          @click="showChangePass = true"
        />
        <Button
          icon="pi pi-sign-out"
          severity="contrast"
          text
          rounded
          title="Đăng xuất"
          @click="handleLogout"
        />
      </div>
    </header>

    <main class="flex-1 w-full p-4 lg:p-5">
      <RouterView />
    </main>

    <!-- Modal Đổi mật khẩu (bắt buộc ở lần đăng nhập đầu tiên) -->
    <Dialog
      v-model:visible="showChangePass"
      modal
      :closable="!portalAuth.mustChangePassword"
      :close-on-escape="!portalAuth.mustChangePassword"
      header="Đổi mật khẩu Cổng Doanh nghiệp"
      class="w-full max-w-md mx-4"
    >
      <div class="space-y-3 pt-1">
        <Message v-if="portalAuth.mustChangePassword" severity="warn" :closable="false">
          Bạn đang sử dụng <strong>mật khẩu mặc định</strong> được cấp qua email. Vui lòng đổi sang mật khẩu mới trước khi sử dụng hệ thống.
        </Message>
        <Message v-if="passError" severity="error" :closable="false">
          {{ passError }}
        </Message>

        <form class="space-y-3" @submit.prevent="submitChangePassword">
          <div class="space-y-1">
            <label class="block text-slate-700">Mật khẩu hiện tại *</label>
            <Password v-model="passForm.current_password" :feedback="false" toggle-mask fluid input-class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-700">Mật khẩu mới (tối thiểu 6 ký tự) *</label>
            <Password v-model="passForm.new_password" toggle-mask fluid input-class="w-full" />
          </div>
          <div class="space-y-1">
            <label class="block text-slate-700">Xác nhận mật khẩu mới *</label>
            <Password v-model="passForm.confirm_password" :feedback="false" toggle-mask fluid input-class="w-full" />
          </div>

          <div class="flex justify-end gap-2 pt-2">
            <Button
              v-if="!portalAuth.mustChangePassword"
              label="Đóng"
              severity="secondary"
              text
              size="small"
              @click="showChangePass = false"
            />
            <Button
              type="submit"
              label="Xác nhận đổi mật khẩu"
              icon="pi pi-check"
              size="small"
              :loading="savingPass"
            />
          </div>
        </form>
      </div>
    </Dialog>

    <!-- Modal Góp ý & Báo lỗi gửi ADMIN -->
    <FeedbackDialog v-model:visible="showFeedbackDialog" mode="portal" />
  </div>
</template>
