<script setup>
import { computed, onMounted, ref } from 'vue'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Message from 'primevue/message'
import Dialog from 'primevue/dialog'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'

const toast = useToast()

const loading = ref(false)
const savingRole = ref(false)
const savingOverrides = ref(false)
const syncingLegacy = ref(false)
const togglingRole2fa = ref(false)
const disable2faDialog = ref(false)
const totpSchemaReady = ref(true)

const roles = ref([])
const permissions = ref([])
const users = ref([])

const selectedRoleId = ref(null)
const selectedRolePermIds = ref([])
const selectedRoleScope = ref('OWN')

const selectedUserId = ref(null)
const userOverrides = ref([]) // [{ permission_id, effect, note }]

const groupedPermissions = computed(() => {
  const map = {}
  for (const p of permissions.value) {
    if (!map[p.module]) map[p.module] = []
    map[p.module].push(p)
  }
  return Object.entries(map).map(([module, items]) => ({ module, items }))
})

const selectedRole = computed(() => roles.value.find((r) => r.id === selectedRoleId.value) || null)

async function loadData() {
  loading.value = true
  try {
    const [rbacData, userData] = await Promise.all([
      http.get('/admin/rbac/overview'),
      http.get('/admin/users'),
    ])
    roles.value = rbacData.roles || []
    permissions.value = rbacData.permissions || []
    totpSchemaReady.value = rbacData.totp_schema_ready !== false
    users.value = userData.items || []

    if (roles.value.length > 0 && !selectedRoleId.value) {
      selectRole(roles.value[0].id)
    } else if (selectedRoleId.value) {
      selectRole(selectedRoleId.value)
    }

    if (users.value.length > 0 && !selectedUserId.value) {
      selectUser(users.value[0].id)
    } else if (selectedUserId.value) {
      selectUser(selectedUserId.value)
    }
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    loading.value = false
  }
}

function selectRole(roleId) {
  selectedRoleId.value = roleId
  const role = roles.value.find((r) => r.id === roleId)
  if (role) {
    selectedRolePermIds.value = [...(role.permission_ids || [])]
    selectedRoleScope.value = role.default_data_scope || 'OWN'
  }
}

function toggleModulePermissions(items, checked) {
  const set = new Set(selectedRolePermIds.value)
  for (const p of items) {
    if (checked) set.add(p.id)
    else set.delete(p.id)
  }
  selectedRolePermIds.value = Array.from(set)
}

async function saveRolePermissions() {
  if (!selectedRole.value) return
  savingRole.value = true
  try {
    const res = await http.put(`/admin/rbac/roles/${selectedRole.value.id}/permissions`, {
      permission_ids: selectedRolePermIds.value,
      default_data_scope: selectedRoleScope.value,
    })
    toast.add({ severity: 'success', summary: 'Đã lưu', detail: res.message, life: 3000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    savingRole.value = false
  }
}

function selectUser(userId) {
  selectedUserId.value = userId
  const u = users.value.find((x) => x.id === userId)
  userOverrides.value = (u?.overrides || []).map((o) => ({
    permission_id: o.permission_id,
    effect: o.effect,
    note: o.note || '',
  }))
}

function addOverrideRow() {
  if (!permissions.value.length) return
  userOverrides.value.push({
    permission_id: permissions.value[0].id,
    effect: 'ALLOW',
    note: 'Cấp quyền bổ sung',
  })
}

function removeOverrideRow(idx) {
  userOverrides.value.splice(idx, 1)
}

async function saveUserOverrides() {
  if (!selectedUserId.value) return
  savingOverrides.value = true
  try {
    const res = await http.put(`/admin/rbac/users/${selectedUserId.value}/overrides`, {
      overrides: userOverrides.value,
    })
    toast.add({ severity: 'success', summary: 'Đã lưu', detail: res.message, life: 3000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    savingOverrides.value = false
  }
}

async function syncFromLegacy() {
  syncingLegacy.value = true
  try {
    const res = await http.post('/admin/rbac/sync-from-legacy', {})
    toast.add({ severity: 'success', summary: 'Đồng bộ thành công', detail: res.message, life: 3500 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi', detail: err.message, life: 4000 })
  } finally {
    syncingLegacy.value = false
  }
}

async function applyRole2fa(require2fa, disableExisting = false) {
  if (!selectedRole.value) return
  togglingRole2fa.value = true
  try {
    const res = await http.post(`/admin/rbac/roles/${selectedRole.value.id}/2fa`, {
      require_2fa: require2fa,
      disable_existing: disableExisting,
    })
    disable2faDialog.value = false
    toast.add({ severity: 'success', summary: 'Đã cập nhật 2FA nhóm', detail: res.message, life: 4000 })
    await loadData()
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi cấu hình 2FA', detail: err.message, life: 4500 })
  } finally {
    togglingRole2fa.value = false
  }
}

onMounted(loadData)
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3">
      <div>
        <h2 class="text-base font-bold text-slate-800">Quản trị Ma trận Phân quyền RBAC</h2>
        <p class="text-xs text-slate-500">
          Chỉ tài khoản có quyền <code class="font-mono">system.rbac.manage</code> mới được truy cập và mọi thay đổi đều ghi Audit Log.
        </p>
      </div>
      <Button
        v-permission="'system.rbac.manage'"
        icon="pi pi-refresh"
        label="Đồng bộ quyền mặc định từ tài khoản cán bộ"
        severity="secondary"
        outlined
        :loading="syncingLegacy"
        @click="syncFromLegacy"
      />
    </div>

    <div class="bg-white rounded-xl border border-slate-200 p-4">
      <Tabs value="0">
        <TabList>
          <Tab value="0">1. Quyền theo Vai trò (9 Roles)</Tab>
          <Tab value="1">2. Quyền đặc thù theo Cán bộ (Overrides)</Tab>
        </TabList>
        <TabPanels>
          <!-- Tab 1: Roles -->
          <TabPanel value="0">
            <div class="grid grid-cols-1 lg:grid-cols-12 gap-4 pt-3">
              <!-- Role list -->
              <div class="lg:col-span-4 space-y-2">
                <button
                  v-for="r in roles"
                  :key="r.id"
                  type="button"
                  :class="[
                    'w-full text-left p-3 rounded-lg border transition-colors',
                    selectedRoleId === r.id
                      ? 'border-blue-500 bg-blue-50/70'
                      : 'border-slate-200 hover:bg-slate-50',
                  ]"
                  @click="selectRole(r.id)"
                >
                  <div class="flex items-center justify-between gap-2">
                    <span class="font-semibold text-sm text-slate-800">{{ r.name }}</span>
                    <div class="flex items-center gap-1 shrink-0">
                      <Tag v-if="r.require_2fa" value="2FA" severity="success" class="!text-[10px]" />
                      <Tag :value="r.default_data_scope" severity="info" class="!text-[10px]" />
                    </div>
                  </div>
                  <div class="text-xs text-slate-500 mt-0.5 font-mono">
                    {{ r.code }} · {{ r.permission_ids.length }} quyền · {{ r.totp_enabled_users || 0 }}/{{ r.total_users || 0 }} đã cài 2FA
                  </div>
                </button>
              </div>

              <!-- Role permission editor -->
              <div v-if="selectedRole" class="lg:col-span-8 space-y-4">
                <div class="p-3 bg-slate-50 rounded-lg border border-slate-200 space-y-3">
                  <div class="flex flex-wrap items-center justify-between gap-3">
                    <div>
                      <div class="font-bold text-slate-800">{{ selectedRole.name }} ({{ selectedRole.code }})</div>
                      <div class="text-xs text-slate-500">{{ selectedRole.description }}</div>
                    </div>
                    <div class="flex items-center gap-2">
                      <Select
                        v-model="selectedRoleScope"
                        :options="['ALL', 'MULTI_REGION', 'REGION', 'OWN']"
                        :disabled="selectedRole.code === 'SUPER_ADMIN'"
                        class="w-40"
                      />
                      <Button
                        v-permission="'system.rbac.manage'"
                        icon="pi pi-save"
                        label="Lưu vai trò"
                        :disabled="selectedRole.code === 'SUPER_ADMIN'"
                        :loading="savingRole"
                        @click="saveRolePermissions"
                      />
                    </div>
                  </div>

                  <!-- Bật / Tắt xác thực 2FA theo nhóm vai trò -->
                  <div class="pt-2.5 border-t border-slate-200/80 flex flex-wrap items-center justify-between gap-2">
                    <div class="flex flex-wrap items-center gap-2 text-xs">
                      <i class="pi pi-shield text-slate-600" />
                      <span class="font-semibold text-slate-700">Google Authenticator (2FA) theo nhóm:</span>
                      <Tag
                        :value="selectedRole.require_2fa ? 'Bắt buộc BẬT 2FA' : 'Không bắt buộc'"
                        :severity="selectedRole.require_2fa ? 'success' : 'secondary'"
                      />
                      <span class="text-slate-500">
                        ({{ selectedRole.totp_enabled_users || 0 }}/{{ selectedRole.total_users || 0 }} cán bộ đang bật)
                      </span>
                    </div>
                    <div v-permission="'system.rbac.manage'" class="flex flex-wrap items-center gap-2">
                      <Button
                        v-if="!selectedRole.require_2fa"
                        label="Bật bắt buộc 2FA cho nhóm"
                        icon="pi pi-lock"
                        severity="success"
                        size="small"
                        :disabled="!totpSchemaReady"
                        :loading="togglingRole2fa"
                        @click="applyRole2fa(true, false)"
                      />
                      <Button
                        v-if="!selectedRole.require_2fa && (selectedRole.totp_enabled_users || 0) > 0"
                        label="Gỡ 2FA hàng loạt của nhóm"
                        icon="pi pi-times"
                        severity="danger"
                        outlined
                        size="small"
                        :disabled="!totpSchemaReady"
                        :loading="togglingRole2fa"
                        @click="applyRole2fa(false, true)"
                      />
                      <Button
                        v-if="selectedRole.require_2fa"
                        label="Tắt bắt buộc 2FA cho nhóm"
                        icon="pi pi-unlock"
                        severity="warn"
                        outlined
                        size="small"
                        :disabled="!totpSchemaReady"
                        :loading="togglingRole2fa"
                        @click="disable2faDialog = true"
                      />
                    </div>
                  </div>
                </div>

                <Message v-if="selectedRole.code === 'SUPER_ADMIN'" severity="info" :closable="false">
                  Vai trò SUPER_ADMIN mặc định sở hữu toàn bộ quyền hệ thống và được bảo vệ khỏi việc gỡ quyền.
                </Message>

                <div class="space-y-3 max-h-[560px] overflow-y-auto pr-1">
                  <div v-for="grp in groupedPermissions" :key="grp.module" class="border border-slate-200 rounded-lg p-3">
                    <div class="flex items-center justify-between mb-2 pb-1.5 border-b border-slate-100">
                      <span class="text-xs font-bold uppercase tracking-wider text-blue-700">{{ grp.module }}</span>
                      <div v-if="selectedRole.code !== 'SUPER_ADMIN'" class="flex gap-2">
                        <button type="button" class="text-xs text-blue-600 hover:underline" @click="toggleModulePermissions(grp.items, true)">Chọn hết</button>
                        <button type="button" class="text-xs text-slate-500 hover:underline" @click="toggleModulePermissions(grp.items, false)">Bỏ hết</button>
                      </div>
                    </div>
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-2">
                      <label v-for="p in grp.items" :key="p.id" class="flex items-start gap-2 text-xs text-slate-700 cursor-pointer">
                        <Checkbox
                          v-model="selectedRolePermIds"
                          :value="p.id"
                          :disabled="selectedRole.code === 'SUPER_ADMIN'"
                        />
                        <div>
                          <div class="font-medium">{{ p.name }}</div>
                          <div class="font-mono text-[11px] text-slate-400">{{ p.code }}</div>
                        </div>
                      </label>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </TabPanel>

          <!-- Tab 2: User Overrides -->
          <TabPanel value="1">
            <div class="space-y-4 pt-3">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <Select
                  :model-value="selectedUserId"
                  :options="users"
                  option-label="hoten"
                  option-value="id"
                  filter
                  placeholder="Chọn cán bộ"
                  class="w-full md:w-96"
                  @update:model-value="selectUser"
                />
                <div class="flex gap-2">
                  <Button v-permission="'system.rbac.manage'" icon="pi pi-plus" label="Thêm ghi đè quyền" severity="secondary" outlined @click="addOverrideRow" />
                  <Button v-permission="'system.rbac.manage'" icon="pi pi-save" label="Lưu ghi đè" :loading="savingOverrides" @click="saveUserOverrides" />
                </div>
              </div>

              <div v-if="!userOverrides.length" class="p-6 text-center text-sm text-slate-500 border border-dashed border-slate-300 rounded-lg">
                Cán bộ này hiện không có quyền đặc thù (chỉ kế thừa theo các Vai trò đã gán).
              </div>

              <div v-else class="space-y-2">
                <div
                  v-for="(ovr, idx) in userOverrides"
                  :key="idx"
                  class="grid grid-cols-1 md:grid-cols-12 gap-2 items-center p-2.5 bg-slate-50 rounded-lg border border-slate-200"
                >
                  <div class="md:col-span-6">
                    <Select
                      v-model="ovr.permission_id"
                      :options="permissions"
                      option-label="name"
                      option-value="id"
                      filter
                      fluid
                    />
                  </div>
                  <div class="md:col-span-2">
                    <Select v-model="ovr.effect" :options="['ALLOW', 'DENY']" fluid />
                  </div>
                  <div class="md:col-span-3">
                    <input
                      v-model="ovr.note"
                      type="text"
                      placeholder="Ghi chú"
                      class="w-full px-3 py-2 text-sm border border-slate-300 rounded-md bg-white"
                    />
                  </div>
                  <div class="md:col-span-1 text-right">
                    <Button icon="pi pi-trash" severity="danger" text rounded @click="removeOverrideRow(idx)" />
                  </div>
                </div>
              </div>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>

    <!-- Modal xác nhận tắt 2FA theo nhóm vai trò -->
    <Dialog v-model:visible="disable2faDialog" modal header="Tắt bắt buộc 2FA cho nhóm vai trò" class="w-full max-w-lg mx-4">
      <div v-if="selectedRole" class="space-y-3 pt-1">
        <Message severity="warn" :closable="false">
          Bạn đang tắt chính sách bắt buộc Google Authenticator (2FA) cho nhóm <strong>{{ selectedRole.name }}</strong>.
        </Message>
        <p class="text-slate-600">
          Hiện có <strong>{{ selectedRole.totp_enabled_users || 0 }}</strong> cán bộ thuộc nhóm này đang bật 2FA. Vui lòng chọn phương án áp dụng:
        </p>
      </div>
      <template #footer>
        <div class="flex flex-wrap items-center justify-end gap-2">
          <Button label="Hủy" severity="secondary" text size="small" @click="disable2faDialog = false" />
          <Button
            label="Chỉ tắt bắt buộc (giữ 2FA đã cài)"
            severity="secondary"
            outlined
            size="small"
            :loading="togglingRole2fa"
            @click="applyRole2fa(false, false)"
          />
          <Button
            label="Tắt bắt buộc & Gỡ 2FA cả nhóm"
            severity="danger"
            size="small"
            :loading="togglingRole2fa"
            @click="applyRole2fa(false, true)"
          />
        </div>
      </template>
    </Dialog>
  </div>
</template>
