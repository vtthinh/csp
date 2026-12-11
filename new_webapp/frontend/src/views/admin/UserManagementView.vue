<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import Password from 'primevue/password'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'
import { useConfirm } from 'primevue/useconfirm'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const toast = useToast()
const confirm = useConfirm()
const router = useRouter()
const auth = useAuthStore()

const loading = ref(false)
const users = ref([])
const allRoles = ref([])

const filters = reactive({
  q: '',
  ma_i: '',
  trangthai: '',
})

const regionOptions = [
  { label: 'Tất cả miền', value: '' },
  { label: 'Miền Bắc (A)', value: 'A' },
  { label: 'Miền Nam (B)', value: 'B' },
  { label: 'Miền Trung (C)', value: 'C' },
]

const statusOptions = [
  { label: 'Tất cả trạng thái', value: '' },
  { label: 'Đang hoạt động (Enable)', value: 'Enable' },
  { label: 'Đã khóa (Disable)', value: 'Disable' },
]

const flagGroups = [
  {
    title: 'Quyền nghiệp vụ cốt lõi (8 cờ)',
    items: [
      { key: 'quyentn', label: 'Tiếp nhận (quyentn)' },
      { key: 'quyenxl', label: 'Xử lý hồ sơ (quyenxl)' },
      { key: 'quyentd', label: 'Thẩm định NB (quyentd)' },
      { key: 'quyengv', label: 'Giao việc (quyengv)' },
      { key: 'quyenpd', label: 'Phê duyệt NB (quyenpd)' },
      { key: 'quyentdtt', label: 'Thẩm định TT (quyentdtt)' },
      { key: 'quyenlc', label: 'Duyệt LC & Gia hạn (quyenlc)' },
      { key: 'quyenkt', label: 'Kế toán (quyenkt)' },
    ],
  },
  {
    title: 'Quyền Danh mục, Phôi & CODE (8 cờ)',
    items: [
      { key: 'quyendn', label: 'Doanh nghiệp (quyendn)' },
      { key: 'quyencn', label: 'Cấp CODE DN (quyencn)' },
      { key: 'quyensp', label: 'Tên sản phẩm (quyensp)' },
      { key: 'quyenqc', label: 'QCVN (quyenqc)' },
      { key: 'quyeniso', label: 'Chứng chỉ ISO (quyeniso)' },
      { key: 'quyenhsx', label: 'Hãng sản xuất (quyenhsx)' },
      { key: 'quyendvdk', label: 'Đơn vị đo kiểm (quyendvdk)' },
      { key: 'quyenseri', label: 'Serial phôi GCN (quyenseri)' },
    ],
  },
]

const editVisible = ref(false)
const isEditing = ref(false)
const saving = ref(false)
const editForm = reactive({
  id: null,
  hoten: '',
  email: '',
  gioitinh: 'Nam',
  phongban: 'Phòng Chứng nhận',
  chucdanh: 'Chuyên viên',
  ma_i: 'A',
  abc: '',
  trangthai: 'Enable',
  role_ids: [],
  quyentn: false,
  quyengv: false,
  quyenpd: false,
  quyenkt: false,
  quyensp: false,
  quyenxl: true,
  quyentd: true,
  quyenqc: false,
  quyeniso: false,
  quyenseri: false,
  quyendn: false,
  quyendvdk: false,
  quyenhsx: false,
  quyencn: false,
  quyenlc: false,
  quyentdtt: false,
})

const tempPassDialog = ref(false)
const tempPassInfo = reactive({ email: '', password: '' })

const transferDialog = ref(false)
const transferSaving = ref(false)
const transferForm = reactive({ target_user_id: null, current_password: '' })

async function loadUsers() {
  loading.value = true
  try {
    const data = await http.get('/admin/users', { params: filters })
    users.value = data.items || []
    allRoles.value = data.roles || []
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function openCreate() {
  isEditing.value = false
  Object.assign(editForm, {
    id: null,
    hoten: '',
    email: '',
    gioitinh: 'Nam',
    phongban: 'Phòng Chứng nhận',
    chucdanh: 'Chuyên viên',
    ma_i: 'A',
    abc: '',
    trangthai: 'Enable',
    role_ids: [],
    quyentn: false,
    quyengv: false,
    quyenpd: false,
    quyenkt: false,
    quyensp: false,
    quyenxl: true,
    quyentd: true,
    quyenqc: false,
    quyeniso: false,
    quyenseri: false,
    quyendn: false,
    quyendvdk: false,
    quyenhsx: false,
    quyencn: false,
    quyenlc: false,
    quyentdtt: false,
  })
  editVisible.value = true
}

function openEdit(row) {
  isEditing.value = true
  Object.assign(editForm, {
    id: row.id,
    hoten: row.hoten || '',
    email: row.email || '',
    gioitinh: row.gioitinh || 'Nam',
    phongban: row.phongban || '',
    chucdanh: row.chucdanh || '',
    ma_i: row.ma_i || 'A',
    abc: row.abc || '',
    trangthai: row.trangthai || 'Enable',
    role_ids: [...(row.role_ids || [])],
    quyentn: Boolean(row.quyentn),
    quyengv: Boolean(row.quyengv),
    quyenpd: Boolean(row.quyenpd),
    quyenkt: Boolean(row.quyenkt),
    quyensp: Boolean(row.quyensp),
    quyenxl: Boolean(row.quyenxl),
    quyentd: Boolean(row.quyentd),
    quyenqc: Boolean(row.quyenqc),
    quyeniso: Boolean(row.quyeniso),
    quyenseri: Boolean(row.quyenseri),
    quyendn: Boolean(row.quyendn),
    quyendvdk: Boolean(row.quyendvdk),
    quyenhsx: Boolean(row.quyenhsx),
    quyencn: Boolean(row.quyencn),
    quyenlc: Boolean(row.quyenlc),
    quyentdtt: Boolean(row.quyentdtt),
  })
  editVisible.value = true
}

async function saveUser() {
  saving.value = true
  try {
    if (isEditing.value) {
      await http.put(`/admin/users/${editForm.id}`, { ...editForm })
      toast.add({ severity: 'success', summary: 'Thành công', detail: 'Đã cập nhật thông tin cán bộ.', life: 3000 })
    } else {
      const res = await http.post('/admin/users', { ...editForm })
      tempPassInfo.email = editForm.email
      tempPassInfo.password = res.temporary_password || ''
      tempPassDialog.value = true
      toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 3500 })
    }
    editVisible.value = false
    await loadUsers()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi lưu dữ liệu', detail: err.message, life: 4000 })
  } finally {
    saving.value = false
  }
}

function confirmResetPassword(row) {
  confirm.require({
    message: `Reset mật khẩu ngẫu nhiên cho cán bộ "${row.hoten}" (${row.email})? Cán bộ sẽ phải đổi mật khẩu ở lần đăng nhập kế tiếp.`,
    header: 'Xác nhận Reset mật khẩu',
    icon: 'pi pi-key',
    acceptLabel: 'Reset ngay',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.post(`/admin/users/${row.id}/reset-password`, {})
        tempPassInfo.email = row.email
        tempPassInfo.password = res.temporary_password || ''
        tempPassDialog.value = true
        toast.add({ severity: 'success', summary: 'Đã reset', detail: res.message, life: 3500 })
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function confirmReset2fa(row) {
  confirm.require({
    message: `Reset Google Authenticator (2FA) của cán bộ "${row.hoten}" (${row.email})? Cán bộ sẽ không cần mã OTP hiện tại ở lần đăng nhập tới (hoặc sẽ quét lại mã QR mới nếu nhóm bắt buộc 2FA).`,
    header: 'Xác nhận Reset Google Authenticator',
    icon: 'pi pi-shield',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Reset 2FA',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.post(`/admin/users/${row.id}/reset-2fa`, {})
        toast.add({ severity: 'success', summary: 'Đã reset 2FA', detail: res.message, life: 4000 })
        await loadUsers()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function confirmUnlock(row) {
  confirm.require({
    message: `Mở khóa đăng nhập ngay cho cán bộ "${row.hoten}" (đang bị khóa tạm thời do nhập sai ${row.failed_attempts} lần)?`,
    header: 'Mở khóa tài khoản đăng nhập',
    icon: 'pi pi-lock-open',
    acceptLabel: 'Mở khóa ngay',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        const res = await http.post(`/admin/users/${row.id}/unlock`, {})
        toast.add({ severity: 'success', summary: 'Đã mở khóa', detail: res.message, life: 3500 })
        await loadUsers()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

function confirmDelete(row) {
  confirm.require({
    message: `Xác nhận xóa tài khoản "${row.hoten}" (${row.email}) khỏi hệ thống?`,
    header: 'Xác nhận xóa cán bộ',
    icon: 'pi pi-exclamation-triangle',
    acceptClass: 'p-button-danger',
    acceptLabel: 'Xóa',
    rejectLabel: 'Hủy',
    accept: async () => {
      try {
        await http.delete(`/admin/users/${row.id}`)
        toast.add({ severity: 'success', summary: 'Đã xóa', detail: 'Đã xóa tài khoản cán bộ.', life: 3000 })
        await loadUsers()
      } catch (err) {
        toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
      }
    },
  })
}

async function copyTempPassword() {
  try {
    await navigator.clipboard.writeText(tempPassInfo.password)
    toast.add({ severity: 'info', summary: 'Đã sao chép', detail: 'Đã copy mật khẩu tạm vào clipboard.', life: 2000 })
  } catch {
    // Fallback
  }
}

async function submitTransferSuperAdmin() {
  if (!transferForm.target_user_id || !transferForm.current_password) {
    toast.add({ severity: 'warn', summary: 'Thiếu thông tin', detail: 'Chọn cán bộ nhận và nhập mật khẩu hiện tại.', life: 3000 })
    return
  }
  transferSaving.value = true
  try {
    const res = await http.post('/admin/users/transfer-super-admin', { ...transferForm })
    toast.add({ severity: 'success', summary: 'Thành công', detail: res.message, life: 4000 })
    transferDialog.value = false
    transferForm.target_user_id = null
    transferForm.current_password = ''
    await auth.fetchMe(true)
    await loadUsers()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    transferSaving.value = false
  }
}

onMounted(loadUsers)
</script>

<template>
  <div class="space-y-4">
    <!-- Toolbar -->
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2">
        <InputText
          v-model="filters.q"
          placeholder="Tìm họ tên, email, phòng ban..."
          class="w-64"
          @keyup.enter="loadUsers"
        />
        <Select v-model="filters.ma_i" :options="regionOptions" option-label="label" option-value="value" class="w-40" @change="loadUsers" />
        <Select v-model="filters.trangthai" :options="statusOptions" option-label="label" option-value="value" class="w-48" @change="loadUsers" />
        <Button icon="pi pi-search" label="Lọc" severity="secondary" outlined @click="loadUsers" />
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <Button
          v-permission="'system.rbac.manage'"
          icon="pi pi-shield"
          label="Ma trận phân quyền RBAC"
          severity="secondary"
          outlined
          @click="router.push('/admin/rbac')"
        />
        <Button
          v-permission="'system.user.manage'"
          icon="pi pi-user-edit"
          label="Chuyển giao Admin"
          severity="warn"
          outlined
          @click="transferDialog = true"
        />
        <Button
          v-permission="'system.user.manage'"
          icon="pi pi-plus"
          label="Thêm cán bộ"
          @click="openCreate"
        />
      </div>
    </div>

    <!-- Table -->
    <div class="bg-white rounded-xl border border-slate-200 overflow-hidden">
      <DataTable :value="users" :loading="loading" paginator :rows="20" striped-rows size="small" responsive-layout="scroll">
        <Column field="id" header="ID" style="width: 65px" />
        <Column field="hoten" header="Họ tên & Email" style="min-width: 220px">
          <template #body="{ data }">
            <div class="font-semibold text-slate-800">{{ data.hoten }}</div>
            <div class="text-xs text-slate-500">{{ data.email }}</div>
          </template>
        </Column>
        <Column header="Đơn vị / Miền" style="min-width: 180px">
          <template #body="{ data }">
            <div class="text-sm text-slate-700">{{ data.phongban }}</div>
            <div class="text-xs text-slate-500">{{ data.chucdanh }} · Miền: <strong>{{ data.ma_i }}</strong><span v-if="data.abc"> ({{ data.abc }})</span></div>
          </template>
        </Column>
        <Column header="Vai trò RBAC" style="min-width: 220px">
          <template #body="{ data }">
            <div class="flex flex-wrap gap-1">
              <Tag
                v-for="r in data.roles"
                :key="r.id"
                :value="r.code"
                :severity="r.code === 'SUPER_ADMIN' ? 'danger' : 'info'"
                class="!text-[11px]"
              />
              <span v-if="!data.roles.length" class="text-xs text-slate-400">Chưa gán role</span>
            </div>
          </template>
        </Column>
        <Column header="Trạng thái" style="width: 145px">
          <template #body="{ data }">
            <div class="flex flex-col gap-1 items-start">
              <Tag :value="data.trangthai" :severity="data.trangthai === 'Enable' ? 'success' : 'danger'" />
              <Tag v-if="data.is_locked" :value="`Khóa (${data.failed_attempts} lần)`" severity="warn" class="!text-[11px]" />
            </div>
          </template>
        </Column>
        <Column header="Bảo mật 2FA" style="width: 135px">
          <template #body="{ data }">
            <Tag v-if="data.totp_enabled" value="Đã bật 2FA" severity="success" />
            <Tag v-else-if="data.require_2fa_by_role" value="Chờ cài 2FA" severity="warn" />
            <span v-else class="text-xs text-slate-400">Chưa bật</span>
          </template>
        </Column>
        <Column header="Đăng nhập gần nhất" style="width: 155px">
          <template #body="{ data }">
            <span class="text-xs text-slate-600">{{ data.last_login_at || 'Chưa ghi nhận' }}</span>
          </template>
        </Column>
        <Column header="Thao tác" style="width: 185px">
          <template #body="{ data }">
            <div class="flex items-center gap-1">
              <Button v-permission="'system.user.manage'" icon="pi pi-pencil" text rounded size="small" title="Sửa & Phân quyền" @click="openEdit(data)" />
              <Button v-permission="'system.user.manage'" icon="pi pi-key" text rounded size="small" severity="warn" title="Reset mật khẩu" @click="confirmResetPassword(data)" />
              <Button
                v-if="data.is_locked"
                v-permission="'system.user.manage'"
                icon="pi pi-lock-open"
                text
                rounded
                size="small"
                severity="success"
                title="Mở khóa đăng nhập tạm thời"
                @click="confirmUnlock(data)"
              />
              <Button
                v-if="data.totp_enabled"
                v-permission="'system.user.manage'"
                icon="pi pi-shield"
                text
                rounded
                size="small"
                severity="info"
                title="Reset Google Authenticator (2FA)"
                @click="confirmReset2fa(data)"
              />
              <Button
                v-permission="'system.user.manage'"
                icon="pi pi-trash"
                text
                rounded
                size="small"
                severity="danger"
                title="Xóa cán bộ"
                :disabled="data.level === 0 || data.id === auth.user?.id"
                @click="confirmDelete(data)"
              />
            </div>
          </template>
        </Column>
      </DataTable>
    </div>

    <!-- Modal Thêm / Sửa Cán bộ -->
    <Dialog v-model:visible="editVisible" modal :header="isEditing ? 'Cập nhật Cán bộ & Phân quyền' : 'Thêm Cán bộ mới'" class="w-full max-w-3xl mx-4">
      <div class="space-y-4 pt-1">
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Họ tên *</label>
            <InputText v-model="editForm.hoten" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Email đăng nhập *</label>
            <InputText v-model="editForm.email" type="email" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Phòng ban / Chi nhánh *</label>
            <InputText v-model="editForm.phongban" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Chức danh</label>
            <InputText v-model="editForm.chucdanh" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Miền công tác chính</label>
            <Select
              v-model="editForm.ma_i"
              :options="[
                { label: 'Miền Bắc (A)', value: 'A' },
                { label: 'Miền Nam (B)', value: 'B' },
                { label: 'Miền Trung (C)', value: 'C' },
              ]"
              option-label="label"
              option-value="value"
              fluid
            />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Phạm vi liên miền (VD: 'A','B')</label>
            <InputText v-model="editForm.abc" placeholder="Để trống nếu chỉ 1 miền" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Giới tính</label>
            <Select v-model="editForm.gioitinh" :options="['Nam', 'Nữ']" fluid />
          </div>
          <div class="flex flex-col gap-1">
            <label class="text-xs font-semibold text-slate-600">Trạng thái tài khoản</label>
            <Select v-model="editForm.trangthai" :options="['Enable', 'Disable']" fluid />
          </div>
        </div>

        <div class="flex flex-col gap-1">
          <label class="text-xs font-semibold text-slate-600">Vai trò phân quyền (RBAC)</label>
          <MultiSelect
            v-model="editForm.role_ids"
            :options="allRoles"
            option-label="name"
            option-value="id"
            placeholder="Chọn một hoặc nhiều vai trò"
            display="chip"
            fluid
          />
        </div>

        <div v-for="grp in flagGroups" :key="grp.title" class="border border-slate-200 rounded-lg p-3 bg-slate-50/70">
          <div class="text-xs font-bold text-slate-700 mb-2">{{ grp.title }}</div>
          <div class="grid grid-cols-2 sm:grid-cols-4 gap-2.5">
            <label v-for="item in grp.items" :key="item.key" class="flex items-center gap-2 text-xs text-slate-700 cursor-pointer">
              <Checkbox v-model="editForm[item.key]" :binary="true" />
              <span>{{ item.label }}</span>
            </label>
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2 border-t border-slate-100">
          <Button label="Hủy" severity="secondary" text @click="editVisible = false" />
          <Button label="Lưu thông tin" icon="pi pi-save" :loading="saving" @click="saveUser" />
        </div>
      </div>
    </Dialog>

    <!-- Modal hiển thị mật khẩu tạm -->
    <Dialog v-model:visible="tempPassDialog" modal header="Mật khẩu tạm vừa khởi tạo" class="w-full max-w-md mx-4">
      <div class="space-y-3">
        <Message severity="info" :closable="false">
          Cán bộ <strong>{{ tempPassInfo.email }}</strong> sẽ được yêu cầu đổi mật khẩu ngay khi đăng nhập.
        </Message>
        <div class="flex items-center gap-2 p-3 bg-slate-100 rounded-lg border border-slate-200">
          <code class="flex-1 text-lg font-bold tracking-wider text-slate-900 select-all">{{ tempPassInfo.password }}</code>
          <Button icon="pi pi-copy" label="Copy" size="small" @click="copyTempPassword" />
        </div>
        <div class="flex justify-end">
          <Button label="Đóng" @click="tempPassDialog = false" />
        </div>
      </div>
    </Dialog>

    <!-- Modal Chuyển giao SUPER_ADMIN -->
    <Dialog v-model:visible="transferDialog" modal header="Chuyển giao quyền Quản trị tối cao (SUPER_ADMIN)" class="w-full max-w-md mx-4">
      <div class="space-y-4">
        <Message severity="warn" :closable="false">
          Sau khi chuyển giao, tài khoản của bạn sẽ hạ về quyền thường (level 5) và tài khoản được chọn sẽ trở thành SUPER_ADMIN mới.
        </Message>
        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Chọn cán bộ nhận quyền</label>
          <Select
            v-model="transferForm.target_user_id"
            :options="users.filter((u) => u.trangthai === 'Enable' && u.id !== auth.user?.id)"
            option-label="hoten"
            option-value="id"
            filter
            placeholder="Chọn cán bộ đang hoạt động"
            fluid
          />
        </div>
        <div class="flex flex-col gap-1.5">
          <label class="text-sm font-medium text-slate-700">Xác nhận mật khẩu hiện tại của bạn</label>
          <Password v-model="transferForm.current_password" :feedback="false" toggle-mask fluid input-class="w-full" />
        </div>
        <div class="flex justify-end gap-2">
          <Button label="Hủy" severity="secondary" text @click="transferDialog = false" />
          <Button label="Xác nhận chuyển giao" severity="danger" icon="pi pi-check" :loading="transferSaving" @click="submitTransferSuperAdmin" />
        </div>
      </div>
    </Dialog>
  </div>
</template>
