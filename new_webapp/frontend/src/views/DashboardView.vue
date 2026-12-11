<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import Chart from 'primevue/chart'
import Select from 'primevue/select'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ProgressBar from 'primevue/progressbar'
import { useToast } from 'primevue/usetoast'
import { http } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import KpiCard from '@/components/dashboard/KpiCard.vue'

const router = useRouter()
const toast = useToast()
const auth = useAuthStore()

const loading = ref(false)
const data = ref(null)
const trendTab = ref('dossier')
const rightTab = ref('workload')
let pollTimer = null

const nowYear = new Date().getFullYear()
const filters = reactive({ year: nowYear, month: 0, region: 'ALL' })

const yearOptions = Array.from({ length: 6 }, (_, i) => nowYear - 4 + i).map((y) => ({ label: `Năm ${y}`, value: y }))
const monthOptions = [
  { label: 'Cả năm', value: 0 },
  ...Array.from({ length: 12 }, (_, i) => ({ label: `Tháng ${i + 1}`, value: i + 1 })),
]
const REGION_LABEL = { A: 'MB', B: 'MN', C: 'MT' }
const REGION_FULL = { A: 'Miền Bắc (MB)', B: 'Miền Nam (MN)', C: 'Miền Trung (MT)' }
const regionOptions = computed(() => {
  const regs = data.value?.scope?.available_regions || auth.allowedRegions || []
  const opts = regs.filter((r) => REGION_FULL[r]).map((r) => ({ label: REGION_FULL[r], value: r }))
  return opts.length > 1 ? [{ label: 'Tất cả miền', value: 'ALL' }, ...opts] : opts
})

// ------------------------------------------------------------------ format
function fmtNumber(v) {
  return Number(v || 0).toLocaleString('vi-VN')
}
function fmtMoney(v) {
  return `${Number(v || 0).toLocaleString('vi-VN')} đ`
}
function fmtMoneyShort(v) {
  const n = Number(v || 0)
  if (Math.abs(n) >= 1e9) return `${(n / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 2 })} tỷ`
  if (Math.abs(n) >= 1e6) return `${(n / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tr`
  return n.toLocaleString('vi-VN')
}
function deltaClass(pct) {
  if (pct === null || pct === undefined) return 'text-slate-400'
  return pct >= 0 ? 'text-emerald-600' : 'text-rose-600'
}
function deltaText(pct) {
  if (pct === null || pct === undefined) return 'Chưa có kỳ trước'
  return `${pct >= 0 ? '▲' : '▼'} ${Math.abs(pct).toLocaleString('vi-VN')}% so với kỳ trước`
}

// ------------------------------------------------------------------ data
async function loadOverview(silent = false) {
  if (!silent) loading.value = true
  try {
    data.value = await http.get('/dashboard/overview', {
      params: { year: filters.year, month: filters.month, region: filters.region, ...(silent ? { silent_check: '1' } : {}) },
      silent,
    })
    if (!data.value?.capabilities?.workload && rightTab.value === 'workload') rightTab.value = 'mine'
  } catch (err) {
    if (!silent) toast.add({ severity: 'error', summary: 'Không tải được Dashboard', detail: err.message, life: 4500 })
  } finally {
    loading.value = false
  }
}

watch(filters, () => loadOverview(false))

onMounted(() => {
  loadOverview(false)
  pollTimer = setInterval(() => {
    if (document.visibilityState === 'visible') loadOverview(true)
  }, 90000)
})
onBeforeUnmount(() => {
  if (pollTimer) clearInterval(pollTimer)
})

// ------------------------------------------------------------------ navigation
function regionQuery() {
  return filters.region !== 'ALL' ? { ma_i: filters.region } : {}
}
function goList(query = {}) {
  router.push({ name: 'dossiers', query: { ...regionQuery(), ...query } })
}
function goReceived() {
  goList({ date_from: data.value?.filters?.period_from, date_to: data.value?.filters?.period_to })
}
function goOpen() {
  goList({ show_completed: '0' })
}
function goStatuses(statuses, extra = {}) {
  goList({ trang_thai: statuses.join(','), ...extra })
}
function goTask(t) {
  if (t.route) router.push(t.route)
  else goList(t.query || {})
}
function goDossier(row) {
  router.push({ name: 'dossier-detail', params: { id: row.id } })
}

// ------------------------------------------------------------------ KPI helpers
const kpi = computed(() => data.value?.kpi || null)
const periodLabel = computed(() => {
  const f = data.value?.filters
  if (!f) return ''
  return f.month > 0 ? `Tháng ${f.month}/${f.year}` : `Năm ${f.year}`
})
const gcnPtEntries = computed(() => Object.entries(kpi.value?.gcn?.by_pt || {}))
const maxStage = computed(() => Math.max(1, ...(data.value?.pipeline?.stages || []).map((s) => s.dossiers)))

// ------------------------------------------------------------------ charts
const MONTH_LABELS = ['T1', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'T8', 'T9', 'T10', 'T11', 'T12']
const baseOptions = {
  responsive: true,
  maintainAspectRatio: false,
  interaction: { mode: 'index', intersect: false },
  plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, usePointStyle: true } } },
}

const trendDossierData = computed(() => ({
  labels: MONTH_LABELS,
  datasets: [
    { type: 'bar', label: 'Hồ sơ tiếp nhận', data: data.value?.trend?.received || [], backgroundColor: '#38bdf8', borderRadius: 4, order: 2 },
    { type: 'line', label: 'GCN đã cấp', data: data.value?.trend?.gcn || [], borderColor: '#10b981', backgroundColor: '#10b981', tension: 0.3, pointRadius: 3, order: 1 },
  ],
}))
const trendDossierOptions = {
  ...baseOptions,
  scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
}

const trendRevenueData = computed(() => ({
  labels: MONTH_LABELS,
  datasets: [
    { type: 'bar', label: 'Đã thu (có hóa đơn)', data: data.value?.trend?.revenue_paid || [], backgroundColor: '#10b981', borderRadius: 4, stack: 'rev' },
    { type: 'bar', label: 'Chờ thu', data: data.value?.trend?.revenue_pending || [], backgroundColor: '#fbbf24', borderRadius: 4, stack: 'rev' },
  ],
}))
const trendRevenueOptions = {
  ...baseOptions,
  scales: {
    x: { stacked: true },
    y: { stacked: true, beginAtZero: true, ticks: { callback: (v) => fmtMoneyShort(v) } },
  },
  plugins: {
    ...baseOptions.plugins,
    tooltip: { callbacks: { label: (ctx) => `${ctx.dataset.label}: ${fmtMoney(ctx.parsed.y)}` } },
  },
}

const PALETTE = ['#0ea5e9', '#8b5cf6', '#f59e0b', '#10b981', '#f43f5e', '#64748b', '#06b6d4', '#ec4899', '#84cc16', '#f97316', '#6366f1']
const ptDonutData = computed(() => {
  const rows = data.value?.distribution?.by_pt || []
  return {
    labels: rows.map((r) => r.label),
    datasets: [{ data: rows.map((r) => r.count), backgroundColor: PALETTE, borderWidth: 0 }],
  }
})
const originDonutData = computed(() => {
  const rows = data.value?.distribution?.by_origin || []
  return {
    labels: rows.map((r) => r.label),
    datasets: [{ data: rows.map((r) => r.count), backgroundColor: ['#06b6d4', '#f59e0b', '#94a3b8', '#8b5cf6'], borderWidth: 0 }],
  }
})
const buildPieData = (rows) => ({
  labels: (rows || []).map((r) => r.label),
  datasets: [{ data: (rows || []).map((r) => r.count), backgroundColor: PALETTE, borderWidth: 1, borderColor: '#ffffff' }],
})
const manufacturerPieData = computed(() => buildPieData(data.value?.distribution?.by_manufacturer))
const labPieData = computed(() => buildPieData(data.value?.distribution?.by_lab))
const qcvnPieData = computed(() => buildPieData(data.value?.distribution?.by_qcvn))

const donutOptions = {
  responsive: true,
  maintainAspectRatio: false,
  cutout: '62%',
  plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, usePointStyle: true } } },
}
const pieOptions = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: {
      position: 'bottom',
      labels: {
        boxWidth: 10,
        usePointStyle: true,
        generateLabels: (chart) => {
          const ds = chart.data.datasets?.[0]
          const labels = chart.data.labels || []
          const bg = ds?.backgroundColor || []
          return labels.map((lbl, idx) => {
            const text = String(lbl || '')
            const shortText = text.length > 26 ? `${text.slice(0, 24)}…` : text
            return {
              text: `${shortText} (${ds?.data?.[idx] ?? 0})`,
              fillStyle: bg[idx % bg.length],
              strokeStyle: '#ffffff',
              lineWidth: 1,
              hidden: !chart.getDataVisibility(idx),
              index: idx,
            }
          })
        },
      },
    },
    tooltip: {
      callbacks: {
        label: (ctx) => {
          const val = Number(ctx.parsed || 0)
          const total = (ctx.dataset?.data || []).reduce((s, n) => s + Number(n || 0), 0)
          const pct = total > 0 ? ((val / total) * 100).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) : '0'
          return `${ctx.label}: ${val.toLocaleString('vi-VN')} lượt/SP (${pct}%)`
        },
      },
    },
  },
}
const hasPtData = computed(() => (data.value?.distribution?.by_pt || []).some((r) => r.count > 0))
const hasOriginData = computed(() => (data.value?.distribution?.by_origin || []).some((r) => r.count > 0))
const hasManufacturerData = computed(() => (data.value?.distribution?.by_manufacturer || []).some((r) => r.count > 0))
const hasLabData = computed(() => (data.value?.distribution?.by_lab || []).some((r) => r.count > 0))
const hasQcvnData = computed(() => (data.value?.distribution?.by_qcvn || []).some((r) => r.count > 0))

// ------------------------------------------------------------------ misc
function deadlineTag(row) {
  const d = Number(row.days_left)
  if (d < 0) return { text: `Quá hạn ${Math.abs(d)} ngày`, severity: 'danger' }
  if (d === 0) return { text: 'Đến hạn hôm nay', severity: 'warn' }
  return { text: `Còn ${d} ngày`, severity: 'warn' }
}
const myTasksActive = computed(() => (data.value?.my_tasks || []).filter((t) => t.count > 0))
const myTasksTotal = computed(() => myTasksActive.value.reduce((s, t) => s + t.count, 0))

const alertRows = computed(() => {
  const a = data.value?.alerts
  if (!a) return []
  const rows = [
    { key: 'ext', icon: 'pi pi-calendar-clock', tone: 'amber', label: 'Đề nghị gia hạn deadline chờ duyệt', count: a.pending_extension, go: () => goStatuses(['Chờ phê duyệt gia hạn xử lý']) },
    { key: 'tr', icon: 'pi pi-arrows-h', tone: 'amber', label: 'Hồ sơ chờ luân chuyển miền', count: a.pending_transfer, go: () => router.push('/transfers') },
    { key: 'stop', icon: 'pi pi-pause-circle', tone: 'amber', label: 'Đề nghị dừng xử lý chờ duyệt', count: a.pending_stop, go: () => goStatuses(['Chờ phê duyệt dừng xử lý']) },
    { key: 'resume', icon: 'pi pi-play-circle', tone: 'amber', label: 'Đề nghị tiếp tục xử lý chờ duyệt', count: a.pending_resume, go: () => goStatuses(['Chờ phê duyệt tiếp tục xử lý']) },
  ]
  for (const c of a.catalogs || []) {
    rows.push({ key: `cat-${c.label}`, icon: 'pi pi-book', tone: 'sky', label: `Danh mục chưa duyệt: ${c.label}`, count: c.count, go: () => router.push(c.route) })
  }
  if (a.gaps) {
    rows.push({
      key: 'gaps',
      icon: 'pi pi-exclamation-triangle',
      tone: 'rose',
      label: `Lủng số năm ${a.gaps.year} (HS ${a.gaps.dossier} · GCN ${a.gaps.gcn} · TBP ${a.gaps.tbp})`,
      count: a.gaps.total,
      go: () => router.push('/reports/pending-gcn'),
    })
  }
  if (a.iso) {
    rows.push({ key: 'iso-exp', icon: 'pi pi-shield', tone: 'rose', label: 'Chứng chỉ ISO đã hết hạn', count: a.iso.expired, go: () => router.push('/catalogs/iso-certificates') })
    rows.push({ key: 'iso-soon', icon: 'pi pi-shield', tone: 'amber', label: 'Chứng chỉ ISO sắp hết hạn (< 50 ngày)', count: a.iso.expiring, go: () => router.push('/catalogs/iso-certificates') })
  }
  return rows
})
const TONE_BADGE = {
  amber: 'bg-amber-100 text-amber-700',
  rose: 'bg-rose-100 text-rose-700',
  sky: 'bg-sky-100 text-sky-700',
}
const financeRoute = computed(() => (auth.can('invoice.confirm_paid') ? '/accounting/invoices' : '/reports/accounting'))
</script>

<template>
  <div class="space-y-4">
    <!-- Header + Bộ lọc nhanh -->
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-slate-900">Tổng quan điều hành</h1>
        <p class="text-slate-500 mt-0.5">
          Số liệu {{ periodLabel }} · Phạm vi dữ liệu: {{ data?.scope?.data_scope || auth.dataScope }}
          <span v-if="data?.generated_at"> · Cập nhật {{ data.generated_at.slice(11, 16) }}</span>
        </p>
      </div>
      <div class="flex flex-wrap items-center gap-2">
        <Select v-model="filters.year" :options="yearOptions" option-label="label" option-value="value" class="w-32" />
        <Select v-model="filters.month" :options="monthOptions" option-label="label" option-value="value" class="w-32" />
        <Select
          v-if="regionOptions.length > 1"
          v-model="filters.region"
          :options="regionOptions"
          option-label="label"
          option-value="value"
          class="w-44"
        />
        <Button icon="pi pi-refresh" severity="secondary" outlined size="small" :loading="loading" title="Tải lại" @click="loadOverview(false)" />
      </div>
    </div>

    <div v-if="!data && loading" class="bg-white border border-slate-200 rounded-xl p-10 text-center text-slate-500">
      <i class="pi pi-spin pi-spinner mr-2" />Đang tổng hợp số liệu...
    </div>

    <template v-if="data">
      <!-- ================= HÀNG 1: KPI ================= -->
      <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-5 gap-3">
        <!-- 1. Hồ sơ tiếp nhận -->
        <KpiCard title="Hồ sơ tiếp nhận (trong kỳ)" icon="pi pi-inbox" tone="sky" @click="goReceived">
          <div class="text-3xl text-slate-900 leading-none">{{ fmtNumber(kpi.received.total) }}</div>
          <div :class="deltaClass(kpi.received.pct)">{{ deltaText(kpi.received.pct) }}</div>
          <div v-if="kpi.received.by_region" class="flex flex-wrap gap-1.5 pt-0.5">
            <span
              v-for="(n, r) in kpi.received.by_region"
              :key="r"
              class="px-2 py-0.5 rounded-md bg-slate-100 text-slate-700 hover:bg-sky-100 cursor-pointer"
              @click.stop="goList({ ma_i: r, date_from: data.filters.period_from, date_to: data.filters.period_to })"
            >
              {{ REGION_LABEL[r] }}: {{ fmtNumber(n) }}
            </span>
          </div>
        </KpiCard>

        <!-- 2. Đang xử lý -->
        <KpiCard title="Hồ sơ đang xử lý (hiện tại)" icon="pi pi-spinner-dotted" tone="violet" @click="goOpen">
          <div class="text-3xl text-slate-900 leading-none">{{ fmtNumber(kpi.in_progress.total) }}</div>
          <div class="space-y-1 pt-0.5">
            <div class="flex justify-between hover:text-sky-700 cursor-pointer" @click.stop="goStatuses(['Chờ phân công'])">
              <span class="text-slate-500">Chờ phân công</span><span class="text-slate-900">{{ fmtNumber(kpi.in_progress.cho_phan_cong) }}</span>
            </div>
            <div
              class="flex justify-between hover:text-sky-700 cursor-pointer"
              @click.stop="goStatuses([...data.pipeline.stages[2].statuses, ...data.pipeline.stages[3].statuses, ...data.pipeline.stages[4].statuses])"
            >
              <span class="text-slate-500">Đang xử lý / thẩm định</span><span class="text-slate-900">{{ fmtNumber(kpi.in_progress.dang_xu_ly) }}</span>
            </div>
            <div class="flex justify-between hover:text-sky-700 cursor-pointer" @click.stop="goStatuses(data.pipeline.stages[5].statuses)">
              <span class="text-slate-500">Chờ TĐTT</span><span class="text-slate-900">{{ fmtNumber(kpi.in_progress.cho_tdtt) }}</span>
            </div>
          </div>
        </KpiCard>

        <!-- 3. Deadline -->
        <KpiCard title="Cảnh báo hạn xử lý" icon="pi pi-clock" tone="rose" :clickable="false">
          <div class="grid grid-cols-2 gap-2">
            <button
              type="button"
              class="rounded-lg border border-rose-200 bg-rose-50 px-2.5 py-2 text-left cursor-pointer hover:bg-rose-100"
              @click="goList({ overdue_only: '1' })"
            >
              <div class="text-3xl text-rose-600 leading-none">{{ fmtNumber(kpi.deadline.overdue) }}</div>
              <div class="text-rose-700 mt-1">Quá hạn</div>
            </button>
            <button
              type="button"
              class="rounded-lg border border-amber-200 bg-amber-50 px-2.5 py-2 text-left cursor-pointer hover:bg-amber-100"
              @click="goList({ due_soon: '1' })"
            >
              <div class="text-3xl text-amber-600 leading-none">{{ fmtNumber(kpi.deadline.due_soon) }}</div>
              <div class="text-amber-700 mt-1">Đến hạn ≤ 2 ngày</div>
            </button>
          </div>
        </KpiCard>

        <!-- 4. GCN -->
        <KpiCard
          title="GCN đã cấp (trong kỳ)"
          icon="pi pi-verified"
          tone="emerald"
          @click="goStatuses(['Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Chờ nộp phí', 'Đã nộp phí', 'Đã trả GCN', 'Hoàn thành'])"
        >
          <div class="text-3xl text-slate-900 leading-none">{{ fmtNumber(kpi.gcn.total) }}</div>
          <div :class="deltaClass(kpi.gcn.pct)">{{ deltaText(kpi.gcn.pct) }}</div>
          <div class="flex flex-wrap gap-1.5 pt-0.5">
            <span v-for="[pt, n] in gcnPtEntries" :key="pt" class="px-2 py-0.5 rounded-md bg-emerald-50 text-emerald-700">
              PT{{ pt }}: {{ fmtNumber(n) }}
            </span>
            <span v-if="gcnPtEntries.length === 0" class="text-slate-400">Chưa cấp GCN trong kỳ</span>
          </div>
        </KpiCard>

        <!-- 5. Doanh thu (chỉ khi có quyền tài chính) -->
        <KpiCard
          v-if="kpi.finance"
          v-permission="['report.accounting', 'invoice.confirm_paid']"
          title="Doanh thu TBP (trong kỳ)"
          icon="pi pi-wallet"
          tone="amber"
          @click="router.push(financeRoute)"
        >
          <div class="text-2xl text-slate-900 leading-none" :title="fmtMoney(kpi.finance.total)">{{ fmtMoneyShort(kpi.finance.total) }} đ</div>
          <div :class="deltaClass(kpi.finance.pct)">{{ deltaText(kpi.finance.pct) }}</div>
          <ProgressBar :value="kpi.finance.paid_rate || 0" :show-value="false" style="height: 6px" />
          <div class="flex justify-between">
            <span class="text-emerald-700">Đã thu {{ fmtMoneyShort(kpi.finance.paid) }} ({{ kpi.finance.paid_count }})</span>
            <span class="text-amber-700">Chờ {{ fmtMoneyShort(kpi.finance.pending) }} ({{ kpi.finance.pending_count }})</span>
          </div>
          <div v-if="kpi.finance.combo_count > 0 || kpi.finance.combo_total > 0" class="pt-1 border-t border-slate-100 text-xs flex justify-between text-sky-700">
            <span>Thu Combo tách riêng ({{ kpi.finance.combo_count }} HS)</span>
            <span class="font-medium" :title="fmtMoney(kpi.finance.combo_total)">{{ fmtMoneyShort(kpi.finance.combo_total) }} đ</span>
          </div>
        </KpiCard>
      </div>

      <!-- ================= HÀNG 2: XU HƯỚNG + CƠ CẤU ================= -->
      <div class="grid grid-cols-1 xl:grid-cols-12 gap-3">
        <div class="xl:col-span-8 bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex flex-wrap items-center justify-between gap-2 mb-2">
            <h2 class="text-slate-800">Xu hướng 12 tháng năm {{ data.filters.year }}</h2>
            <div class="flex items-center gap-1">
              <button
                type="button"
                class="px-2.5 py-1 rounded border cursor-pointer"
                :class="trendTab === 'dossier' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-600 border-slate-200'"
                @click="trendTab = 'dossier'"
              >
                Hồ sơ &amp; GCN
              </button>
              <button
                v-if="data.trend.revenue_paid"
                v-permission="['report.accounting', 'invoice.confirm_paid']"
                type="button"
                class="px-2.5 py-1 rounded border cursor-pointer"
                :class="trendTab === 'revenue' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-600 border-slate-200'"
                @click="trendTab = 'revenue'"
              >
                Doanh thu
              </button>
            </div>
          </div>
          <div class="h-72">
            <Chart v-if="trendTab === 'dossier' || !data.trend.revenue_paid" type="bar" :data="trendDossierData" :options="trendDossierOptions" class="h-full" />
            <Chart v-else type="bar" :data="trendRevenueData" :options="trendRevenueOptions" class="h-full" />
          </div>
        </div>

        <div class="xl:col-span-4 bg-white border border-slate-200 rounded-xl p-4">
          <h2 class="text-slate-800 mb-2">Cơ cấu sản phẩm ({{ periodLabel }})</h2>
          <div class="grid grid-cols-2 gap-2">
            <div>
              <div class="text-center text-slate-500 mb-1">Phương thức</div>
              <div class="h-56">
                <Chart v-if="hasPtData" type="doughnut" :data="ptDonutData" :options="donutOptions" class="h-full" />
                <div v-else class="h-full flex items-center justify-center text-slate-400">Chưa có dữ liệu</div>
              </div>
            </div>
            <div>
              <div class="text-center text-slate-500 mb-1">Nguồn gốc</div>
              <div class="h-56">
                <Chart v-if="hasOriginData" type="doughnut" :data="originDonutData" :options="donutOptions" class="h-full" />
                <div v-else class="h-full flex items-center justify-center text-slate-400">Chưa có dữ liệu</div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ================= HÀNG 2B: BIỂU ĐỒ PIE HÃNG SX / PHÒNG ĐO / QCVN ================= -->
      <div class="grid grid-cols-1 lg:grid-cols-3 gap-3">
        <div class="bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">Hãng sản xuất ({{ periodLabel }})</h2>
            <span class="text-slate-400">Số SP theo hãng</span>
          </div>
          <div class="h-72">
            <Chart v-if="hasManufacturerData" type="pie" :data="manufacturerPieData" :options="pieOptions" class="h-full" />
            <div v-else class="h-full flex items-center justify-center text-slate-400">Chưa có dữ liệu hãng sản xuất</div>
          </div>
        </div>

        <div class="bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">Phòng đo / Đơn vị đo kiểm ({{ periodLabel }})</h2>
            <span class="text-slate-400">Số SP đo tại ĐVĐK</span>
          </div>
          <div class="h-72">
            <Chart v-if="hasLabData" type="pie" :data="labPieData" :options="pieOptions" class="h-full" />
            <div v-else class="h-full flex items-center justify-center text-slate-400">Chưa có dữ liệu đơn vị đo kiểm</div>
          </div>
        </div>

        <div class="bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">Quy chuẩn kỹ thuật ({{ periodLabel }})</h2>
            <span class="text-slate-400">Tách từng QCVN / SP</span>
          </div>
          <div class="h-72">
            <Chart v-if="hasQcvnData" type="pie" :data="qcvnPieData" :options="pieOptions" class="h-full" />
            <div v-else class="h-full flex items-center justify-center text-slate-400">Chưa có dữ liệu QCVN</div>
          </div>
        </div>
      </div>

      <!-- ================= HÀNG 3: PIPELINE + TẢI CÔNG VIỆC ================= -->
      <div class="grid grid-cols-1 xl:grid-cols-2 gap-3">
        <div class="bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">Tiến độ quy trình (hiện tại)</h2>
            <span class="text-slate-400">Số hồ sơ có ≥ 1 sản phẩm ở trạm</span>
          </div>
          <div class="space-y-1">
            <button
              v-for="(st, idx) in data.pipeline.stages"
              :key="st.key"
              type="button"
              class="w-full flex items-center gap-3 rounded-lg px-2 py-1.5 hover:bg-sky-50 cursor-pointer text-left"
              @click="goStatuses(st.statuses)"
            >
              <span class="w-5 h-5 shrink-0 rounded-full bg-slate-100 text-slate-500 inline-flex items-center justify-center text-[11px]">{{ idx + 1 }}</span>
              <span class="w-44 shrink-0 text-slate-700 truncate" :title="st.label">{{ st.label }}</span>
              <span class="flex-1 h-2.5 rounded-full bg-slate-100 overflow-hidden">
                <span
                  class="block h-full rounded-full"
                  :class="st.key === 'cho_nop_phi' ? 'bg-amber-400' : st.key === 'da_nop_phi' ? 'bg-emerald-500' : 'bg-sky-500'"
                  :style="{ width: `${(st.dossiers / maxStage) * 100}%` }"
                />
              </span>
              <span class="w-16 text-right text-slate-900">{{ fmtNumber(st.dossiers) }}</span>
              <span class="w-14 text-right text-slate-400">{{ fmtNumber(st.products) }} SP</span>
            </button>
          </div>
          <div class="flex flex-wrap gap-1.5 mt-3 pt-3 border-t border-slate-100">
            <button
              v-for="s in data.pipeline.side"
              :key="s.key"
              type="button"
              class="px-2.5 py-1 rounded-md border cursor-pointer"
              :class="s.dossiers > 0 ? 'border-amber-200 bg-amber-50 text-amber-800' : 'border-slate-200 text-slate-400'"
              @click="s.key === 'cho_luan_chuyen' ? router.push('/transfers') : goStatuses(s.statuses)"
            >
              {{ s.label }}: {{ fmtNumber(s.dossiers) }}
            </button>
          </div>
        </div>

        <div class="bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">
              {{ rightTab === 'workload' ? 'Tải công việc cán bộ (NXL / NTĐ)' : 'Việc cần tôi xử lý ngay' }}
            </h2>
            <div v-if="data.capabilities.workload" class="flex items-center gap-1">
              <button
                type="button"
                class="px-2.5 py-1 rounded border cursor-pointer"
                :class="rightTab === 'workload' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-600 border-slate-200'"
                @click="rightTab = 'workload'"
              >
                Tải công việc
              </button>
              <button
                type="button"
                class="px-2.5 py-1 rounded border cursor-pointer"
                :class="rightTab === 'mine' ? 'bg-sky-600 text-white border-sky-600' : 'bg-white text-slate-600 border-slate-200'"
                @click="rightTab = 'mine'"
              >
                Việc của tôi <span v-if="myTasksTotal > 0">({{ myTasksTotal }})</span>
              </button>
            </div>
          </div>

          <DataTable v-if="rightTab === 'workload' && data.workload" :value="data.workload" size="small" striped-rows scrollable scroll-height="320px">
            <template #empty>
              <div class="text-center py-6 text-slate-500">Chưa có hồ sơ nào đang được phân công.</div>
            </template>
            <Column header="Cán bộ" style="min-width: 150px">
              <template #body="{ data: r }">{{ r.name }}</template>
            </Column>
            <Column header="NXL đang ôm" style="width: 100px">
              <template #body="{ data: r }">{{ fmtNumber(r.nxl_open) }}</template>
            </Column>
            <Column header="NXL quá hạn" style="width: 100px">
              <template #body="{ data: r }">
                <span :class="r.nxl_overdue > 0 ? 'text-rose-600' : 'text-slate-400'">{{ fmtNumber(r.nxl_overdue) }}</span>
              </template>
            </Column>
            <Column header="NTĐ đang ôm" style="width: 100px">
              <template #body="{ data: r }">{{ fmtNumber(r.ntd_open) }}</template>
            </Column>
            <Column header="NTĐ quá hạn" style="width: 100px">
              <template #body="{ data: r }">
                <span :class="r.ntd_overdue > 0 ? 'text-rose-600' : 'text-slate-400'">{{ fmtNumber(r.ntd_overdue) }}</span>
              </template>
            </Column>
          </DataTable>

          <div v-else class="space-y-1.5">
            <div v-if="myTasksActive.length === 0" class="py-10 text-center text-slate-400">
              <i class="pi pi-check-circle text-2xl text-emerald-500 block mb-1" />
              Không có công việc tồn đọng.
            </div>
            <button
              v-for="t in myTasksActive"
              :key="t.key"
              type="button"
              class="w-full flex items-center gap-3 rounded-lg border border-slate-200 px-3 py-2 hover:border-sky-300 hover:bg-sky-50 cursor-pointer text-left"
              @click="goTask(t)"
            >
              <i :class="[t.icon, 'text-sky-600']" />
              <span class="flex-1 text-slate-700">{{ t.label }}</span>
              <span class="min-w-[26px] text-center px-2 py-0.5 rounded-full bg-sky-100 text-sky-700">{{ t.count }}</span>
            </button>
          </div>
        </div>
      </div>

      <!-- ================= HÀNG 4: DANH SÁCH NÓNG + CẢNH BÁO ================= -->
      <div class="grid grid-cols-1 xl:grid-cols-12 gap-3">
        <div class="xl:col-span-7 bg-white border border-slate-200 rounded-xl p-4">
          <div class="flex items-center justify-between mb-2">
            <h2 class="text-slate-800">Hồ sơ cần ưu tiên (quá hạn / sắp đến hạn)</h2>
            <Button label="Xem tất cả quá hạn" icon="pi pi-arrow-right" icon-pos="right" text size="small" @click="goList({ overdue_only: '1' })" />
          </div>
          <DataTable :value="data.hot_list" size="small" striped-rows scrollable scroll-height="380px" @row-click="(e) => goDossier(e.data)">
            <template #empty>
              <div class="text-center py-8 text-slate-400">
                <i class="pi pi-check-circle text-2xl text-emerald-500 block mb-1" />
                Không có hồ sơ quá hạn hoặc sắp đến hạn.
              </div>
            </template>
            <Column header="Số hồ sơ" style="min-width: 120px">
              <template #body="{ data: r }"><span class="text-sky-700 cursor-pointer">{{ r.so_ho_so }}</span></template>
            </Column>
            <Column header="Doanh nghiệp" style="min-width: 180px">
              <template #body="{ data: r }"><div class="line-clamp-2">{{ r.don_vi_de_nghi_cnhq_vn }}</div></template>
            </Column>
            <Column header="Người xử lý" style="min-width: 120px">
              <template #body="{ data: r }">{{ r.nguoi_xu_ly || '—' }}</template>
            </Column>
            <Column header="Trạng thái" style="min-width: 150px">
              <template #body="{ data: r }"><div class="line-clamp-2">{{ r.trang_thai_summary }}</div></template>
            </Column>
            <Column header="Deadline" style="min-width: 150px">
              <template #body="{ data: r }">
                <div>{{ r.deadline }}</div>
                <Tag :value="deadlineTag(r).text" :severity="deadlineTag(r).severity" />
              </template>
            </Column>
            <Column header="" style="width: 50px">
              <template #body="{ data: r }">
                <Button icon="pi pi-external-link" text rounded size="small" title="Mở chi tiết" @click.stop="goDossier(r)" />
              </template>
            </Column>
          </DataTable>
        </div>

        <div class="xl:col-span-5 bg-white border border-slate-200 rounded-xl p-4">
          <h2 class="text-slate-800 mb-2">Trung tâm cảnh báo &amp; việc chờ duyệt</h2>
          <div class="space-y-1.5">
            <button
              v-for="a in alertRows"
              :key="a.key"
              type="button"
              class="w-full flex items-center gap-3 rounded-lg border px-3 py-2 cursor-pointer text-left hover:border-sky-300"
              :class="a.count > 0 ? 'border-slate-200 bg-white' : 'border-slate-100 bg-slate-50/60'"
              @click="a.go()"
            >
              <i :class="[a.icon, a.count > 0 ? (a.tone === 'rose' ? 'text-rose-500' : a.tone === 'amber' ? 'text-amber-500' : 'text-sky-500') : 'text-slate-300']" />
              <span class="flex-1" :class="a.count > 0 ? 'text-slate-700' : 'text-slate-400'">{{ a.label }}</span>
              <span v-if="a.count > 0" class="min-w-[26px] text-center px-2 py-0.5 rounded-full" :class="TONE_BADGE[a.tone]">{{ a.count }}</span>
              <i v-else class="pi pi-check text-emerald-400" />
            </button>
            <div v-if="alertRows.length === 0" class="py-8 text-center text-slate-400">Không có cảnh báo nào.</div>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>
