<script setup>
import { ref } from 'vue'
import { PDFDocument } from 'pdf-lib'
import Tabs from 'primevue/tabs'
import TabList from 'primevue/tablist'
import Tab from 'primevue/tab'
import TabPanels from 'primevue/tabpanels'
import TabPanel from 'primevue/tabpanel'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import { useToast } from 'primevue/usetoast'

const toast = useToast()
const activeTab = ref('0')

// =========================================================================
// TAB 1: GHÉP PDF (CLIENT-SIDE 100% BẰNG PDF-LIB)
// =========================================================================
const mergeFiles = ref([]) // [{ name, size, pageCount, bytes }]
const mergeOutputName = ref('HoSo_Ghep_CNHQ.pdf')
const merging = ref(false)

async function onSelectMergeFiles(event) {
  const files = Array.from(event.target.files || [])
  for (const f of files) {
    try {
      const bytes = await f.arrayBuffer()
      const doc = await PDFDocument.load(bytes)
      mergeFiles.value.push({
        name: f.name,
        sizeKb: Math.round(f.size / 1024),
        pageCount: doc.getPageCount(),
        bytes,
      })
    } catch {
      toast.add({ severity: 'error', summary: 'File không hợp lệ', detail: `Không đọc được file PDF: ${f.name}`, life: 4000 })
    }
  }
  event.target.value = ''
}

function moveMergeFile(idx, dir) {
  const next = idx + dir
  if (next < 0 || next >= mergeFiles.value.length) return
  const arr = [...mergeFiles.value]
  const tmp = arr[idx]
  arr[idx] = arr[next]
  arr[next] = tmp
  mergeFiles.value = arr
}

async function runMerge() {
  if (mergeFiles.value.length < 2) {
    toast.add({ severity: 'warn', summary: 'Cần ít nhất 2 file', detail: 'Vui lòng chọn tối thiểu 2 file PDF để ghép.', life: 3500 })
    return
  }
  merging.value = true
  try {
    const outDoc = await PDFDocument.create()
    for (const item of mergeFiles.value) {
      const src = await PDFDocument.load(item.bytes)
      const copied = await outDoc.copyPages(src, src.getPageIndices())
      copied.forEach((p) => outDoc.addPage(p))
    }
    const pdfBytes = await outDoc.save()
    triggerDownload(pdfBytes, mergeOutputName.value.endsWith('.pdf') ? mergeOutputName.value : `${mergeOutputName.value}.pdf`)
    toast.add({ severity: 'success', summary: 'Đã ghép PDF thành công', detail: `Tổng ${outDoc.getPageCount()} trang.`, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi ghép PDF', detail: err.message, life: 4500 })
  } finally {
    merging.value = false
  }
}

// =========================================================================
// TAB 2: TÁCH TRANG PDF (CLIENT-SIDE 100%)
// =========================================================================
const splitFile = ref(null) // { name, pageCount, bytes }
const splitRangeExpr = ref('1-1')
const splitOutputName = ref('HoSo_Tach_CNHQ.pdf')
const splitting = ref(false)

async function onSelectSplitFile(event) {
  const f = event.target.files?.[0]
  if (!f) return
  try {
    const bytes = await f.arrayBuffer()
    const doc = await PDFDocument.load(bytes)
    splitFile.value = {
      name: f.name,
      pageCount: doc.getPageCount(),
      bytes,
    }
    splitRangeExpr.value = `1-${Math.min(2, doc.getPageCount())}`
    splitOutputName.value = f.name.replace(/\.pdf$/i, '') + '_tach.pdf'
  } catch {
    toast.add({ severity: 'error', summary: 'Lỗi đọc PDF', detail: `Không đọc được file: ${f.name}`, life: 4000 })
  }
  event.target.value = ''
}

function parsePageRanges(expr, maxPages) {
  const result = []
  const parts = String(expr || '').split(',').map((s) => s.trim()).filter(Boolean)
  for (const part of parts) {
    if (part.includes('-')) {
      const [aStr, bStr] = part.split('-').map((s) => s.trim())
      const a = Number(aStr)
      const b = Number(bStr)
      if (!Number.isInteger(a) || !Number.isInteger(b) || a < 1 || b > maxPages || a > b) {
        throw new Error(`Khoảng trang "${part}" không hợp lệ (file có ${maxPages} trang).`)
      }
      for (let i = a; i <= b; i++) result.push(i - 1)
    } else {
      const n = Number(part)
      if (!Number.isInteger(n) || n < 1 || n > maxPages) {
        throw new Error(`Số trang "${part}" không hợp lệ (file có ${maxPages} trang).`)
      }
      result.push(n - 1)
    }
  }
  if (result.length === 0) throw new Error('Vui lòng nhập ít nhất 1 trang cần tách.')
  return result
}

async function runSplit() {
  if (!splitFile.value) return
  splitting.value = true
  try {
    const indices = parsePageRanges(splitRangeExpr.value, splitFile.value.pageCount)
    const src = await PDFDocument.load(splitFile.value.bytes)
    const outDoc = await PDFDocument.create()
    const copied = await outDoc.copyPages(src, indices)
    copied.forEach((p) => outDoc.addPage(p))
    const pdfBytes = await outDoc.save()
    triggerDownload(pdfBytes, splitOutputName.value.endsWith('.pdf') ? splitOutputName.value : `${splitOutputName.value}.pdf`)
    toast.add({ severity: 'success', summary: 'Đã tách PDF thành công', detail: `Đã trích xuất ${indices.length} trang.`, life: 3500 })
  } catch (err) {
    toast.add({ severity: 'error', summary: 'Lỗi tách PDF', detail: err.message, life: 4500 })
  } finally {
    splitting.value = false
  }
}

function triggerDownload(uint8Array, filename) {
  const blob = new Blob([uint8Array], { type: 'application/pdf' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(url), 2000)
}
</script>

<template>
  <div class="space-y-4">
    <div>
      <h1 class="text-slate-900">Tiện ích Ghép / Tách file PDF (An toàn trực tiếp trên trình duyệt)</h1>
      <p class="text-slate-500 mt-0.5">
        Xử lý 100% cục bộ bằng pdf-lib ngay trên trình duyệt của bạn — không upload tệp mật lên máy chủ, loại bỏ hoàn toàn rủi ro Path Traversal.
      </p>
    </div>

    <div class="bg-white border border-slate-200 rounded-lg p-3">
      <Tabs v-model:value="activeTab">
        <TabList>
          <Tab value="0">Ghép nhiều file PDF (Merge)</Tab>
          <Tab value="1">Tách / Trích xuất trang PDF (Split)</Tab>
        </TabList>

        <TabPanels>
          <!-- TAB 0: MERGE -->
          <TabPanel value="0">
            <div class="space-y-3 pt-2">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <input
                  type="file"
                  accept="application/pdf"
                  multiple
                  class="border border-slate-300 rounded px-2.5 py-1.5 bg-white"
                  @change="onSelectMergeFiles"
                />
                <div class="flex items-center gap-2">
                  <InputText v-model="mergeOutputName" placeholder="Tên file sau khi ghép" class="w-64" />
                  <Button
                    label="Ghép & Tải PDF"
                    icon="pi pi-file-pdf"
                    size="small"
                    :loading="merging"
                    :disabled="mergeFiles.length < 2"
                    @click="runMerge"
                  />
                </div>
              </div>

              <div v-if="mergeFiles.length === 0" class="text-center py-8 text-slate-500 border border-dashed border-slate-300 rounded">
                Chọn 2 hoặc nhiều file PDF để sắp xếp thứ tự và ghép thành 1 file duy nhất.
              </div>
              <div v-else class="space-y-1.5">
                <div
                  v-for="(f, idx) in mergeFiles"
                  :key="idx"
                  class="flex items-center justify-between gap-2 border border-slate-200 rounded px-3 py-2 bg-slate-50"
                >
                  <div>
                    <span class="text-slate-800">{{ idx + 1 }}. {{ f.name }}</span>
                    <span class="text-slate-500 ml-2">({{ f.pageCount }} trang · {{ f.sizeKb }} KB)</span>
                  </div>
                  <div class="flex items-center gap-1">
                    <Button icon="pi pi-arrow-up" severity="secondary" text rounded size="small" :disabled="idx === 0" @click="moveMergeFile(idx, -1)" />
                    <Button icon="pi pi-arrow-down" severity="secondary" text rounded size="small" :disabled="idx === mergeFiles.length - 1" @click="moveMergeFile(idx, 1)" />
                    <Button icon="pi pi-trash" severity="danger" text rounded size="small" @click="mergeFiles.splice(idx, 1)" />
                  </div>
                </div>
              </div>
            </div>
          </TabPanel>

          <!-- TAB 1: SPLIT -->
          <TabPanel value="1">
            <div class="space-y-3 pt-2">
              <div class="space-y-1">
                <label class="block text-slate-600">Chọn file PDF nguồn</label>
                <input
                  type="file"
                  accept="application/pdf"
                  class="border border-slate-300 rounded px-2.5 py-1.5 bg-white"
                  @change="onSelectSplitFile"
                />
              </div>

              <div v-if="splitFile" class="space-y-3 bg-slate-50 border border-slate-200 rounded p-3">
                <Message severity="info" :closable="false">
                  File đang chọn: {{ splitFile.name }} — Tổng cộng {{ splitFile.pageCount }} trang.
                </Message>
                <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                  <div class="space-y-1">
                    <label class="block text-slate-600">Các trang cần tách (VD: 1-3, 5, 7-9)</label>
                    <InputText v-model="splitRangeExpr" class="w-full" />
                  </div>
                  <div class="space-y-1">
                    <label class="block text-slate-600">Tên file kết quả</label>
                    <InputText v-model="splitOutputName" class="w-full" />
                  </div>
                </div>
                <div class="flex justify-end">
                  <Button label="Tách & Tải PDF" icon="pi pi-scissors" size="small" :loading="splitting" @click="runSplit" />
                </div>
              </div>
            </div>
          </TabPanel>
        </TabPanels>
      </Tabs>
    </div>
  </div>
</template>
