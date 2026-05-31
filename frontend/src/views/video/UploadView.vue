<template>
  <div class="upload-page">
    <div class="page-header">
      <h1 class="page-title">上传视频</h1>
      <p class="page-subtitle">支持 mp4, mkv, avi, mov 等常见格式，单文件最大 5GB</p>
    </div>

    <!-- Step 1: Select File -->
    <div v-if="step === 1" class="upload-step fade-in-up">
      <div class="step-card">
        <div class="step-number">1</div>
        <div class="step-label">选择视频文件</div>
      </div>

      <div
        class="dropzone"
        :class="{ 'dropzone--active': isDragging }"
        @dragover.prevent="isDragging = true"
        @dragleave.prevent="isDragging = false"
        @drop.prevent="onDrop"
        @click="triggerFileInput"
      >
        <input
          ref="fileInputRef"
          type="file"
          accept=".mp4,.mkv,.avi,.mov,.wmv,.flv,.webm,.m4v,.mpg,.mpeg"
          hidden
          @change="onFileInput"
        />
        <div class="dropzone-content">
          <div class="dropzone-icon">
            <svg width="40" height="40" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">
              <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
              <polyline points="17 8 12 3 7 8" />
              <line x1="12" y1="3" x2="12" y2="15" />
            </svg>
          </div>
          <p class="dropzone-text">
            <span class="dropzone-em">点击选择</span> 或拖拽文件到此处
          </p>
          <p class="dropzone-hint">支持格式：mp4, mkv, avi, mov, wmv, flv, webm, m4v</p>
        </div>
      </div>

      <!-- Selected file info -->
      <div v-if="selectedFile" class="file-preview">
        <div class="file-info">
          <div class="file-icon">
            <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
              <polyline points="14 2 14 8 20 8" />
            </svg>
          </div>
          <div class="file-details">
            <div class="file-name">{{ selectedFile.name }}</div>
            <div class="file-size">{{ formatSize(selectedFile.size) }} · {{ computedTotalChunks }} 个分块</div>
          </div>
          <el-button class="file-remove" text @click="clearFile">
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <line x1="18" y1="6" x2="6" y2="18" />
              <line x1="6" y1="6" x2="18" y2="18" />
            </svg>
          </el-button>
        </div>
        <el-button type="primary" size="large" class="next-btn" @click="step = 2">
          继续
          <el-icon><ArrowRight /></el-icon>
        </el-button>
      </div>
    </div>

    <!-- Step 2: Fill info + Upload -->
    <div v-if="step === 2" class="upload-step fade-in-up">
      <div class="step-card">
        <div class="step-number">2</div>
        <div class="step-label">填写信息并上传</div>
      </div>

      <div class="form-card">
        <el-form :model="form" label-position="top">
          <el-form-item label="视频标题" required>
            <el-input v-model="form.Title" placeholder="输入一个吸引人的标题..." size="large" />
          </el-form-item>
          <el-form-item label="描述">
            <el-input
              v-model="form.Description"
              type="textarea"
              :rows="3"
              placeholder="视频描述（可选）"
            />
          </el-form-item>
          <el-form-item label="分类">
            <el-select v-model="form.CategoryId" placeholder="选择分类（可选）" clearable style="width: 100%">
              <el-option
                v-for="cat in categories"
                :key="cat.Id"
                :label="cat.Name"
                :value="cat.Id"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="可见性">
            <el-radio-group v-model="form.Visibility">
              <el-radio value="Public">公开</el-radio>
              <el-radio value="Private">私有</el-radio>
            </el-radio-group>
          </el-form-item>
        </el-form>
      </div>

      <!-- Upload Progress -->
      <div v-if="uploading" class="upload-progress-card">
        <h3 class="progress-title">上传进度</h3>

        <div class="overall-bar">
          <div class="overall-label">
            <span>总进度</span>
            <span>{{ completedChunks }}/{{ totalChunks }} 块 · {{ formatSize(bytesUploaded) }} / {{ formatSize(totalSize) }}</span>
          </div>
          <el-progress
            :percentage="overallPercent"
            :stroke-width="18"
            :text-inside="true"
            :status="uploadStatus"
          />
        </div>

        <div class="stats-row">
          <div class="stat-chip" v-if="uploadSpeed > 0">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <polyline points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
            </svg>
            {{ formatSize(uploadSpeed) }}/s
          </div>
          <div class="stat-chip" v-if="remainingTime">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <circle cx="12" cy="12" r="10" />
              <polyline points="12 6 12 12 16 14" />
            </svg>
            剩余 {{ remainingTime }}
          </div>
        </div>

        <!-- Chunk details -->
        <div v-if="showChunkDetail" class="chunk-toggle">
          <el-button link type="primary" size="small" @click="chunkDetailExpanded = !chunkDetailExpanded">
            {{ chunkDetailExpanded ? '收起分块详情' : '展开分块详情' }}
          </el-button>
        </div>

        <div v-if="chunkDetailExpanded" class="chunk-list">
          <div v-for="chunk in chunkProgress" :key="chunk.index" class="chunk-row">
            <span class="chunk-label">块 {{ chunk.index + 1 }}</span>
            <el-progress
              :percentage="chunk.percent"
              :status="chunk.status"
              :stroke-width="10"
              :show-text="false"
              style="flex:1"
            />
            <span class="chunk-status">{{ chunkStatusText(chunk) }}</span>
          </div>
        </div>

        <div v-if="!chunkDetailExpanded && showChunkDetail" class="active-chunks">
          <div v-for="chunk in activeChunks" :key="chunk.index" class="chunk-row">
            <span class="chunk-label">块 {{ chunk.index + 1 }}</span>
            <el-progress
              :percentage="chunk.percent"
              :stroke-width="10"
              :show-text="false"
              style="flex:1"
            />
            <span class="chunk-status">{{ chunk.percent }}%</span>
          </div>
          <span v-if="activeChunks.length === 0" class="waiting-text">等待中...</span>
        </div>

        <p v-if="overallPercent === 100 && !finalizing" class="status-text">正在合并文件中...</p>
        <p v-if="finalizing" class="status-text status-success">已上传完成，进入转码队列</p>
      </div>

      <!-- Actions -->
      <div class="form-actions">
        <el-button size="large" @click="step = 1" :disabled="uploading">
          <el-icon><ArrowLeft /></el-icon> 上一步
        </el-button>
        <el-button
          v-if="!uploading"
          type="primary"
          size="large"
          :disabled="!form.Title"
          @click="startUpload"
          class="start-btn"
        >
          开始上传
        </el-button>
        <el-button
          v-if="uploading && !completed"
          type="danger"
          size="large"
          plain
          @click="cancelUpload"
        >
          取消上传
        </el-button>
      </div>
    </div>

    <!-- Step 3: Done -->
    <div v-if="step === 3" class="upload-step fade-in-up">
      <div class="success-card">
        <div class="success-icon">
          <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14" />
            <polyline points="22 4 12 14.01 9 11.01" />
          </svg>
        </div>
        <h2 class="success-title">上传成功！</h2>
        <p class="success-desc">视频已进入转码队列，请稍后查看</p>
        <div class="success-actions">
          <el-button type="primary" size="large" @click="$router.push('/')">
            返回首页
          </el-button>
          <el-button size="large" @click="reset()">
            继续上传
          </el-button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted, onUnmounted } from 'vue'
import { ElMessage } from 'element-plus'
import { Upload, ArrowRight, ArrowLeft } from '@element-plus/icons-vue'
import { useRouter } from 'vue-router'
import { getCategories } from '@/api/categories'
import { initUpload, uploadChunk, completeUpload, cancelUpload as apiCancel } from '@/api/upload'
import type { CategoryDto, InitUploadResponse } from '@/types/api'

const router = useRouter()
const step = ref(1)
const selectedFile = ref<File | null>(null)
const uploading = ref(false)
const completed = ref(false)
const finalizing = ref(false)
const isDragging = ref(false)
const fileInputRef = ref<HTMLInputElement>()
const categories = ref<CategoryDto[]>([])
const uploadId = ref('')
const totalChunks = ref(0)
const totalSize = ref(0)
const bytesUploaded = ref(0)
const chunkDetailExpanded = ref(false)
const startTime = ref(0)

const chunkProgress = ref<Array<{
  index: number
  percent: number
  status: 'success' | 'exception' | undefined
  startTime: number
  bytesUploaded: number
}>>([])

const form = reactive({
  Title: '',
  Description: '',
  CategoryId: null as number | null,
  Visibility: 'Public' as string
})

const CHUNK_SIZE = 5 * 1024 * 1024
const MAX_CONCURRENT = 2
const MAX_RETRY = 3
const LARGE_FILE_THRESHOLD = 50

const computedTotalChunks = computed(() => {
  if (!selectedFile.value) return 0
  return Math.ceil(selectedFile.value.size / CHUNK_SIZE)
})

const completedChunks = computed(() => {
  return chunkProgress.value.filter(c => c.status === 'success').length
})

const overallPercent = computed(() => {
  if (totalChunks.value === 0) return 0
  return Math.round((completedChunks.value / totalChunks.value) * 100)
})

const uploadStatus = computed(() => {
  if (chunkProgress.value.some(c => c.status === 'exception')) return 'exception'
  if (overallPercent.value === 100) return 'success'
  return undefined
})

const showChunkDetail = computed(() => totalChunks.value > LARGE_FILE_THRESHOLD)

const activeChunks = computed(() => {
  return chunkProgress.value.filter(c => c.percent > 0 && c.percent < 100 && c.status !== 'success' && c.status !== 'exception')
})

const uploadSpeed = computed(() => {
  if (bytesUploaded.value === 0 || startTime.value === 0) return 0
  const elapsed = (Date.now() - startTime.value) / 1000
  if (elapsed < 1) return 0
  return bytesUploaded.value / elapsed
})

const remainingTime = computed(() => {
  if (uploadSpeed.value === 0) return ''
  const remaining = (totalSize.value - bytesUploaded.value) / uploadSpeed.value
  if (remaining < 60) return `${Math.ceil(remaining)}秒`
  if (remaining < 3600) return `${Math.floor(remaining / 60)}分${Math.ceil(remaining % 60)}秒`
  return `${Math.floor(remaining / 3600)}时${Math.floor((remaining % 3600) / 60)}分`
})

function formatSize(bytes: number): string {
  if (bytes < 1024) return bytes + ' B'
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB'
  if (bytes < 1024 * 1024 * 1024) return (bytes / 1024 / 1024).toFixed(1) + ' MB'
  return (bytes / 1024 / 1024 / 1024).toFixed(2) + ' GB'
}

function onDrop(e: DragEvent) {
  isDragging.value = false
  const file = e.dataTransfer?.files[0]
  if (file) selectedFile.value = file
}

function triggerFileInput() {
  fileInputRef.value?.click()
}

function onFileInput(e: Event) {
  const input = e.target as HTMLInputElement
  if (input.files?.[0]) selectedFile.value = input.files[0]
}

function clearFile() {
  selectedFile.value = null
}

function chunkStatusText(chunk: {status: string}): string {
  if (chunk.status === 'success') return '完成'
  if (chunk.status === 'exception') return '失败'
  return '上传中...'
}

async function startUpload() {
  if (!selectedFile.value || !form.Title) return
  uploading.value = true
  completed.value = false
  finalizing.value = false
  bytesUploaded.value = 0
  startTime.value = Date.now()

  try {
    const chunks = Math.ceil(selectedFile.value.size / CHUNK_SIZE)
    const initRes = await initUpload({
      FileName: selectedFile.value.name,
      TotalChunks: chunks
    })
    uploadId.value = (initRes.data as InitUploadResponse).UploadId
    totalChunks.value = chunks
    totalSize.value = selectedFile.value.size
    chunkProgress.value = Array.from({length: chunks}, (_, i) => ({
      index: i, percent: 0, status: undefined, startTime: 0, bytesUploaded: 0
    }))

    if (chunks > LARGE_FILE_THRESHOLD) {
      chunkDetailExpanded.value = false
    }

    await uploadAllChunks()

    if (cancelled.value) return

    finalizing.value = true
    await completeUpload({
      UploadId: uploadId.value,
      Title: form.Title,
      Description: form.Description || undefined,
      CategoryId: form.CategoryId || undefined,
      Visibility: form.Visibility
    })

    completed.value = true
    uploading.value = false
    finalizing.value = false
    step.value = 3
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '上传失败')
    uploading.value = false
  }
}

const cancelled = ref(false)
let uploadQueue: number[] = []

async function uploadAllChunks() {
  cancelled.value = false
  uploadQueue = chunkProgress.value
    .filter(c => c.status !== 'success')
    .map(c => c.index)

  const workers = Array.from({length: Math.min(MAX_CONCURRENT, uploadQueue.length)}, () => worker())
  await Promise.all(workers)
}

async function worker() {
  while (uploadQueue.length > 0 && !cancelled.value) {
    const idx = uploadQueue.shift()
    if (idx === undefined) break
    await uploadSingleChunk(idx)
  }
}

async function uploadSingleChunk(chunkIndex: number, retry = 0) {
  if (cancelled.value) return
  if (!selectedFile.value || !uploadId.value) return

  const start = chunkIndex * CHUNK_SIZE
  const end = Math.min(start + CHUNK_SIZE, selectedFile.value.size)
  const blob = selectedFile.value.slice(start, end)
  const chunkSize = end - start

  chunkProgress.value[chunkIndex] = {
    ...chunkProgress.value[chunkIndex],
    percent: 1,
    startTime: Date.now(),
    bytesUploaded: 0
  }

  try {
    await uploadChunk(uploadId.value, chunkIndex, blob)
    chunkProgress.value[chunkIndex] = {
      ...chunkProgress.value[chunkIndex],
      percent: 100,
      status: 'success',
      bytesUploaded: chunkSize
    }
    bytesUploaded.value += chunkSize
  } catch (err) {
    if (retry < MAX_RETRY) {
      await new Promise(r => setTimeout(r, 1000 * (retry + 1)))
      await uploadSingleChunk(chunkIndex, retry + 1)
    } else {
      chunkProgress.value[chunkIndex] = {
        ...chunkProgress.value[chunkIndex],
        percent: chunkProgress.value[chunkIndex].percent,
        status: 'exception'
      }
      ElMessage.error(`分块 ${chunkIndex + 1} 上传失败（已重试 ${MAX_RETRY} 次）`)
      throw new Error(`分块 ${chunkIndex + 1} 上传失败`)
    }
  }
}

async function cancelUpload() {
  if (!uploadId.value) return
  try {
    await apiCancel(uploadId.value)
    ElMessage.success('上传已取消')
  } catch {}
  cancelled.value = true
  uploading.value = false
}

function reset() {
  step.value = 1
  selectedFile.value = null
  uploadId.value = ''
  chunkProgress.value = []
  form.Title = ''
  form.Description = ''
  form.CategoryId = null
  form.Visibility = 'Public'
}

onMounted(async () => {
  try {
    const res = await getCategories()
    categories.value = res.data
  } catch {}
})
</script>

<style scoped>
.upload-page {
  max-width: 640px;
  margin: 0 auto;
  animation: fadeIn 0.3s ease;
}

/* ===== Header ===== */
.page-header {
  margin-bottom: var(--space-xl);
}

.page-title {
  font-family: var(--font-display);
  font-size: 28px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-xs);
  letter-spacing: -0.5px;
}

.page-subtitle {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

/* ===== Step Indicator ===== */
.step-card {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  margin-bottom: var(--space-lg);
}

.step-number {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background: var(--color-accent);
  color: white;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
  font-size: 14px;
  font-family: var(--font-display);
  flex-shrink: 0;
}

.step-label {
  font-family: var(--font-display);
  font-size: 16px;
  font-weight: 600;
  color: var(--color-text-primary);
}

/* ===== Dropzone ===== */
.dropzone {
  border: 2px dashed var(--color-border);
  border-radius: var(--radius-lg);
  padding: var(--space-3xl) var(--space-xl);
  text-align: center;
  cursor: pointer;
  transition: all var(--transition-base);
  background: var(--color-surface);
}

.dropzone:hover,
.dropzone--active {
  border-color: var(--color-accent);
  background: var(--color-accent-soft);
}

.dropzone-content {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--space-md);
}

.dropzone-icon {
  color: var(--color-text-tertiary);
  transition: color var(--transition-base);
}

.dropzone:hover .dropzone-icon {
  color: var(--color-accent);
}

.dropzone-text {
  font-size: 15px;
  color: var(--color-text-secondary);
  margin: 0;
}

.dropzone-em {
  color: var(--color-accent);
  font-weight: 500;
}

.dropzone-hint {
  font-size: 12px;
  color: var(--color-text-tertiary);
  margin: 0;
}

/* ===== File Preview ===== */
.file-preview {
  margin-top: var(--space-lg);
}

.file-info {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  padding: var(--space-md);
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-md);
  margin-bottom: var(--space-lg);
}

.file-icon {
  color: var(--color-accent);
  flex-shrink: 0;
}

.file-details {
  flex: 1;
  min-width: 0;
}

.file-name {
  font-size: 14px;
  font-weight: 500;
  color: var(--color-text-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.file-size {
  font-size: 12px;
  color: var(--color-text-tertiary);
  margin-top: 2px;
}

.file-remove {
  color: var(--color-text-tertiary);
  flex-shrink: 0;
}

.file-remove:hover {
  color: var(--color-danger);
}

.next-btn {
  width: 100%;
  border-radius: var(--radius-sm);
  height: 44px;
}

/* ===== Form ===== */
.form-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-md);
  padding: var(--space-xl);
  margin-bottom: var(--space-lg);
}

.form-card :deep(.el-form-item) {
  margin-bottom: var(--space-lg);
}

.form-card :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}

.form-card :deep(.el-form-item__label) {
  color: var(--color-text-secondary);
  font-weight: 500;
  padding-bottom: 6px;
}

/* ===== Upload Progress ===== */
.upload-progress-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-md);
  padding: var(--space-xl);
  margin-bottom: var(--space-lg);
}

.progress-title {
  font-family: var(--font-display);
  font-size: 15px;
  font-weight: 600;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-lg);
}

.overall-bar {
  margin-bottom: var(--space-md);
}

.overall-label {
  display: flex;
  justify-content: space-between;
  margin-bottom: var(--space-sm);
  font-size: 13px;
  color: var(--color-text-secondary);
}

.stats-row {
  display: flex;
  gap: var(--space-md);
  margin-bottom: var(--space-md);
}

.stat-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 4px 12px;
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-full);
  font-size: 12px;
  color: var(--color-text-secondary);
}

.stat-chip svg {
  opacity: 0.5;
}

.chunk-toggle {
  margin-bottom: var(--space-sm);
}

.chunk-list {
  max-height: 240px;
  overflow-y: auto;
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
  padding: var(--space-sm);
}

.chunk-row {
  display: flex;
  align-items: center;
  margin-bottom: 4px;
  padding: 4px 0;
}

.chunk-label {
  width: 55px;
  font-size: 11px;
  color: var(--color-text-tertiary);
  font-variant-numeric: tabular-nums;
}

.chunk-status {
  width: 45px;
  font-size: 11px;
  color: var(--color-text-tertiary);
  text-align: right;
}

.active-chunks {
  margin: var(--space-sm) 0;
}

.waiting-text {
  font-size: 13px;
  color: var(--color-text-tertiary);
}

.status-text {
  text-align: center;
  color: var(--color-text-secondary);
  font-size: 13px;
  margin: var(--space-md) 0 0;
}

.status-success {
  color: var(--color-success);
}

/* ===== Actions ===== */
.form-actions {
  display: flex;
  gap: var(--space-md);
  justify-content: center;
  margin-top: var(--space-xl);
}

.start-btn {
  border-radius: var(--radius-sm);
  min-width: 160px;
}

/* ===== Success ===== */
.success-card {
  text-align: center;
  padding: var(--space-3xl) var(--space-xl);
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-lg);
}

.success-icon {
  color: var(--color-success);
  margin-bottom: var(--space-xl);
}

.success-title {
  font-family: var(--font-display);
  font-size: 24px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-sm);
}

.success-desc {
  font-size: 14px;
  color: var(--color-text-tertiary);
  margin: 0 0 var(--space-xl);
}

.success-actions {
  display: flex;
  gap: var(--space-md);
  justify-content: center;
}
</style>
