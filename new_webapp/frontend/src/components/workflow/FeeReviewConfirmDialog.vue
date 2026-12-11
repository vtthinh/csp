<script setup>
import { computed, ref, watch } from 'vue'
import Dialog from 'primevue/dialog'
import Button from 'primevue/button'
import Checkbox from 'primevue/checkbox'
import InputText from 'primevue/inputtext'
import Textarea from 'primevue/textarea'
import Tag from 'primevue/tag'
import Message from 'primevue/message'

const props = defineProps({
  visible: { type: Boolean, default: false },
  title: { type: String, default: 'Kiểm tra & Xác nhận Biểu phí (TBP)' },
  subtitle: { type: String, default: '' },
  confirmLabel: { type: String, default: 'Xác nhận & Chuyển bước' },
  confirmSeverity: { type: String, default: 'success' },
  loading: { type: Boolean, default: false },
  editable: { type: Boolean, default: false },
  askIssueDate: { type: Boolean, default: false },
  askReason: { type: Boolean, default: false },
  feeData: { type: Object, default: null },
})

const emit = defineEmits(['update:visible', 'confirm'])

const feeConfirmed = ref(false)
const issueDate = ref(new Date().toISOString().slice(0, 10))
const reason = ref('')
const localItems = ref([])
const localVatRate = ref(10)

watch(
  () => [props.visible, props.feeData],
  ([open]) => {
    if (open) {
      feeConfirmed.value = false
      issueDate.value = new Date().toISOString().slice(0, 10)
      reason.value = ''
      localVatRate.value = Number(props.feeData?.vat_rate ?? 10)
      localItems.value = (props.feeData?.items || []).map((it) => ({
        is_active: it.is_active !== undefined ? Boolean(it.is_active) : true,
        stt: it.stt || '',
        loaiphi: it.loaiphi || '',
        is_header: it.dongia === null && it.soluong === null,
        dongia: it.dongia !== null && it.dongia !== undefined ? Number(it.dongia) : null,
        soluong: it.soluong !== null && it.soluong !== undefined ? Number(it.soluong) : null,
        ghichu: it.ghichu || '',
      }))
    }
  },
  { deep: true },
)

const computedSubtotal = computed(() =>
  localItems.value.reduce((sum, it) => {
    if (!it.is_active || it.is_header) return sum
    return sum + Math.round(Number(it.dongia || 0) * Number(it.soluong || 0))
  }, 0),
)
const computedVat = computed(() => Math.round(computedSubtotal.value * (Number(localVatRate.value || 0) / 100)))
const computedTotal = computed(() => computedSubtotal.value + computedVat.value)

function formatMoney(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}

function cancel() {
  emit('update:visible', false)
}

function submit() {
  if (!feeConfirmed.value) return
  emit('confirm', {
    fee_confirmed: true,
    ngay_cap_gcn: issueDate.value,
    reason: reason.value,
    vat_rate: localVatRate.value,
    fee_items: localItems.value.map((it) => ({
      is_active: it.is_active,
      stt: it.stt,
      loaiphi: it.loaiphi,
      dongia: it.is_header ? null : Number(it.dongia || 0),
      soluong: it.is_header ? null : Number(it.soluong || 0),
      ghichu: it.ghichu,
    })),
  })
}
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    :header="title"
    class="w-full max-w-4xl mx-4"
    @update:visible="(v) => emit('update:visible', v)"
  >
    <div class="space-y-3 pt-1">
      <Message severity="info" :closable="false">
        {{ subtitle || 'Vui lòng rà soát kỹ chi tiết Thông báo nộp tiền (TBP) bên dưới và tick xác nhận. Nếu bấm Hủy, trạng thái hồ sơ sẽ giữ nguyên như trước.' }}
      </Message>

      <div v-if="feeData?.so_thong_bao_nop_tien" class="flex items-center gap-2 text-slate-700">
        <span>Số TBP hiện tại:</span>
        <Tag :value="feeData.so_thong_bao_nop_tien" severity="warn" />
      </div>

      <!-- Bảng chi tiết phí -->
      <div class="border border-slate-200 rounded-lg overflow-hidden">
        <div class="grid grid-cols-12 gap-2 bg-slate-100 border-b border-slate-200 px-2.5 py-2 text-slate-700">
          <div class="col-span-1">STT</div>
          <div class="col-span-5">Khoản phí</div>
          <div class="col-span-2 text-right">Đơn giá (đ)</div>
          <div class="col-span-1 text-center">SL</div>
          <div class="col-span-2 text-right">Thành tiền (đ)</div>
          <div class="col-span-1">Ghi chú</div>
        </div>

        <div v-if="localItems.length === 0" class="py-6 text-center text-slate-500">
          Chưa có dòng phí chi tiết.
        </div>
        <div v-else class="divide-y divide-slate-100 max-h-72 overflow-y-auto">
          <div
            v-for="(it, idx) in localItems"
            :key="idx"
            class="grid grid-cols-12 gap-2 items-center px-2.5 py-1.5"
            :class="it.is_header ? 'bg-slate-50/80 text-slate-800' : 'bg-white'"
          >
            <div class="col-span-1 flex items-center gap-1">
              <Checkbox v-if="editable && !it.is_header" v-model="it.is_active" :binary="true" />
              <span>{{ it.stt }}</span>
            </div>
            <div class="col-span-5 text-slate-800">{{ it.loaiphi }}</div>
            <div class="col-span-2 text-right">
              <template v-if="!it.is_header">
                <InputText v-if="editable" v-model="it.dongia" type="number" class="w-full text-right" />
                <span v-else>{{ formatMoney(it.dongia) }}</span>
              </template>
            </div>
            <div class="col-span-1 text-center">
              <template v-if="!it.is_header">
                <InputText v-if="editable" v-model="it.soluong" type="number" step="0.5" class="w-full text-center" />
                <span v-else>{{ it.soluong }}</span>
              </template>
            </div>
            <div class="col-span-2 text-right text-slate-900">
              <span v-if="!it.is_header">{{ formatMoney(Math.round(Number(it.dongia || 0) * Number(it.soluong || 0))) }}</span>
            </div>
            <div class="col-span-1 text-slate-500 truncate" :title="it.ghichu">{{ it.ghichu || '-' }}</div>
          </div>
        </div>

        <div class="bg-slate-50 border-t border-slate-200 px-3 py-2 space-y-1 text-right text-slate-700">
          <div>Cộng trước VAT: <span class="text-slate-900">{{ formatMoney(computedSubtotal) }} đ</span></div>
          <div>Thuế GTGT ({{ localVatRate }}%): <span class="text-slate-900">{{ formatMoney(computedVat) }} đ</span></div>
          <div class="text-sky-800">Tổng cộng thanh toán: {{ formatMoney(computedTotal) }} đ</div>
        </div>
      </div>

      <div v-if="askIssueDate || askReason" class="grid grid-cols-1 md:grid-cols-2 gap-3">
        <div v-if="askIssueDate" class="space-y-1">
          <label class="block text-slate-700">Ngày cấp GCN &amp; Thông báo phí *</label>
          <InputText v-model="issueDate" type="date" class="w-full" />
        </div>
        <div v-if="askReason" class="space-y-1" :class="!askIssueDate ? 'md:col-span-2' : ''">
          <label class="block text-slate-700">Ghi chú (tùy chọn)</label>
          <Textarea v-model="reason" rows="2" class="w-full" />
        </div>
      </div>

      <!-- Ô tick xác nhận bắt buộc -->
      <label class="flex items-center gap-2.5 p-3 rounded-lg border cursor-pointer" :class="feeConfirmed ? 'bg-emerald-50 border-emerald-300 text-emerald-900' : 'bg-amber-50 border-amber-300 text-amber-900'">
        <Checkbox v-model="feeConfirmed" :binary="true" />
        <span>
          Tôi xác nhận đã kiểm tra đầy đủ các khoản phí và tổng tiền Thông báo nộp tiền (TBP) ở trên, đồng ý thực hiện chuyển bước.
        </span>
      </label>
    </div>

    <template #footer>
      <Button label="Hủy (không chuyển)" severity="secondary" text size="small" @click="cancel" />
      <Button
        :label="confirmLabel"
        icon="pi pi-check"
        :severity="confirmSeverity"
        size="small"
        :loading="loading"
        :disabled="!feeConfirmed"
        @click="submit"
      />
    </template>
  </Dialog>
</template>
