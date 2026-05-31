<template>
  <div class="dashboard">
    <div class="dashboard-header">
      <div>
        <h2>视频源转码总览</h2>
        <p>近 24 小时上传、转码、输出源和存储状态</p>
      </div>
      <div class="header-actions">
        <span class="updated-at">最后更新：{{ lastUpdated || '--' }}</span>
        <el-button :icon="Refresh" :loading="loading" type="primary" @click="loadOverview">刷新</el-button>
      </div>
    </div>

    <el-row :gutter="16" class="stat-grid">
      <el-col v-for="card in statCards" :key="card.label" :xs="12" :sm="8" :lg="4">
        <el-card shadow="hover" class="stat-card">
          <div class="stat-icon" :style="{ color: card.color, backgroundColor: card.bg }">
            <el-icon><component :is="card.icon" /></el-icon>
          </div>
          <div class="stat-content">
            <div class="stat-value">{{ card.value }}</div>
            <div class="stat-label">{{ card.label }}</div>
            <div class="stat-sub">{{ card.sub }}</div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <el-alert
      v-if="overview?.SourceHealth.Abnormal"
      class="source-alert"
      type="warning"
      show-icon
      :closable="false"
      :title="`发现 ${overview.SourceHealth.Abnormal} 个 Ready 视频源缺少 master.m3u8，请检查转码输出目录。`"
    />

    <el-row :gutter="16" class="section-row">
      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card">
          <template #header>
            <div class="card-header">
              <span>转码状态</span>
              <el-tag size="small" effect="plain">总计 {{ counts.TotalVideos }}</el-tag>
            </div>
          </template>
          <div class="status-list">
            <div v-for="item in transcodeStatusRows" :key="item.label" class="progress-row">
              <div class="progress-meta">
                <span>{{ item.label }}</span>
                <strong>{{ item.value }}</strong>
              </div>
              <el-progress
                :percentage="percent(item.value, counts.TotalVideos)"
                :stroke-width="10"
                :color="item.color"
                :show-text="false"
              />
            </div>
          </div>
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card">
          <template #header>
            <div class="card-header">
              <span>HLS 输出</span>
              <el-tag size="small" type="success" effect="plain">已完成任务</el-tag>
            </div>
          </template>
          <div v-if="qualityStats.length" class="quality-grid">
            <div v-for="item in qualityStats" :key="item.Quality" class="quality-item">
              <span>{{ item.Quality }}</span>
              <strong>{{ item.DoneCount }}</strong>
            </div>
          </div>
          <el-empty v-else description="暂无输出数据" :image-size="60" />

          <el-divider />
          <div class="source-health">
            <div class="progress-meta">
              <span>视频源可用性</span>
              <strong>{{ overview?.SourceHealth.Available ?? 0 }} / {{ overview?.SourceHealth.ReadyTotal ?? 0 }}</strong>
            </div>
            <el-progress
              :percentage="sourceHealthPercent"
              :stroke-width="12"
              :status="overview?.SourceHealth.Abnormal ? 'warning' : 'success'"
            />
          </div>
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card">
          <template #header>
            <div class="card-header">
              <span>存储占用</span>
              <strong>{{ formatBytes(storage.TotalBytes) }}</strong>
            </div>
          </template>
          <div class="storage-list">
            <div v-for="item in storageRows" :key="item.label" class="progress-row">
              <div class="progress-meta">
                <span>{{ item.label }}</span>
                <strong>{{ formatBytes(item.value) }}</strong>
              </div>
              <el-progress
                :percentage="percent(item.value, storage.TotalBytes)"
                :stroke-width="10"
                :color="item.color"
                :show-text="false"
              />
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <el-row :gutter="16" class="section-row">
      <el-col :xs="24" :lg="16">
        <el-card shadow="never" class="section-card table-card">
          <template #header>
            <div class="card-header">
              <span>最近失败任务</span>
              <el-tag size="small" type="danger" effect="plain">{{ overview?.Recent24Hours.Failed ?? 0 }} / 近 24 小时</el-tag>
            </div>
          </template>
          <el-table v-if="recentFailed.length" :data="recentFailed" size="small" stripe>
            <el-table-column prop="Title" label="视频" min-width="180" show-overflow-tooltip />
            <el-table-column prop="Uploader" label="上传人" width="110" show-overflow-tooltip />
            <el-table-column label="失败原因" min-width="180" show-overflow-tooltip>
              <template #default="{ row }">
                <el-text type="danger" size="small">{{ row.ErrorMessage || '转码失败' }}</el-text>
              </template>
            </el-table-column>
            <el-table-column label="失败时间" width="150">
              <template #default="{ row }">{{ formatDate(row.UpdatedAt) }}</template>
            </el-table-column>
            <el-table-column label="操作" width="90" align="center">
              <template #default="{ row }">
                <el-button :icon="RefreshRight" size="small" type="primary" text @click="handleRetry(row.Id)">
                  重试
                </el-button>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无失败任务" :image-size="80" />
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card">
          <template #header>
            <div class="card-header">
              <span>系统资源</span>
              <el-tag size="small" effect="plain">{{ systemTime }}</el-tag>
            </div>
          </template>
          <div class="system-list">
            <div v-for="item in systemRows" :key="item.label" class="progress-row">
              <div class="progress-meta">
                <span>{{ item.label }}</span>
                <strong>{{ item.display }}</strong>
              </div>
              <el-progress
                :percentage="item.percent"
                :stroke-width="10"
                :color="getPercentColor(item.percent)"
                :show-text="false"
              />
            </div>
          </div>
          <div class="gpu-name">{{ overview?.SystemMetrics.GpuName || 'N/A' }}</div>
        </el-card>
      </el-col>
    </el-row>

    <el-row :gutter="16" class="section-row">
      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card table-card">
          <template #header>
            <div class="card-header">
              <span>最近上传</span>
              <el-tag size="small" effect="plain">{{ overview?.Recent24Hours.Uploaded ?? 0 }} / 近 24 小时</el-tag>
            </div>
          </template>
          <video-summary-list :items="recentUploads" time-field="CreatedAt" empty-text="暂无上传记录" />
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card table-card">
          <template #header>
            <div class="card-header">
              <span>最近完成</span>
              <el-tag size="small" type="success" effect="plain">{{ overview?.Recent24Hours.Completed ?? 0 }} / 近 24 小时</el-tag>
            </div>
          </template>
          <video-summary-list :items="recentCompleted" time-field="UpdatedAt" empty-text="暂无完成记录" />
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="8">
        <el-card shadow="never" class="section-card">
          <template #header>
            <div class="card-header">
              <span>分类分布</span>
              <el-tag size="small" effect="plain">{{ overview?.CategoryStats.length ?? 0 }} 个分类</el-tag>
            </div>
          </template>
          <div v-if="categoryStats.length" class="category-list">
            <div v-for="cat in categoryStats" :key="cat.CategoryId" class="progress-row">
              <div class="progress-meta">
                <span>{{ cat.CategoryName }}</span>
                <strong>{{ cat.VideoCount }}</strong>
              </div>
              <el-progress
                :percentage="percent(cat.VideoCount, counts.TotalVideos)"
                :stroke-width="10"
                :show-text="false"
              />
            </div>
          </div>
          <el-empty v-else description="暂无分类数据" :image-size="80" />
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { computed, defineComponent, h, onMounted, ref, type PropType } from 'vue'
import { ElButton, ElEmpty, ElMessage, ElTag } from 'element-plus'
import {
  CircleCheck,
  Clock,
  DataAnalysis,
  Files,
  Loading,
  Refresh,
  RefreshRight,
  VideoCamera,
  WarningFilled
} from '@element-plus/icons-vue'
import { getDashboardOverview, retryTranscode } from '@/api/admin'
import type {
  DashboardOverview,
  DashboardStorageBreakdown,
  DashboardVideoSummary,
  SystemMetrics
} from '@/types/api'

const loading = ref(false)
const overview = ref<DashboardOverview | null>(null)
const lastUpdated = ref('')

const emptyStorage: DashboardStorageBreakdown = {
  OriginalBytes: 0,
  HlsBytes: 0,
  ThumbnailBytes: 0,
  TempBytes: 0,
  TotalBytes: 0
}

const emptyMetrics: SystemMetrics = {
  CpuUsagePercent: 0,
  TotalMemoryBytes: 0,
  UsedMemoryBytes: 0,
  MemoryUsagePercent: 0,
  GpuUsagePercent: null,
  GpuMemoryUsedMB: null,
  GpuMemoryTotalMB: null,
  GpuName: 'N/A',
  DiskUsagePercent: 0,
  DiskTotalBytes: 0,
  DiskFreeBytes: 0,
  Timestamp: '',
  ActiveTranscodeJobs: 0
}

const counts = computed(() => overview.value?.Counts ?? {
  TotalVideos: 0,
  ReadyVideos: 0,
  PendingVideos: 0,
  TranscodingVideos: 0,
  FailedVideos: 0
})

const storage = computed(() => overview.value?.Storage ?? emptyStorage)
const qualityStats = computed(() => overview.value?.QualityStats ?? [])
const recentFailed = computed(() => overview.value?.RecentFailed ?? [])
const recentUploads = computed(() => overview.value?.RecentUploads ?? [])
const recentCompleted = computed(() => overview.value?.RecentCompleted ?? [])
const categoryStats = computed(() => overview.value?.CategoryStats ?? [])
const metrics = computed(() => overview.value?.SystemMetrics ?? emptyMetrics)

const statCards = computed(() => [
  {
    label: '总视频',
    value: counts.value.TotalVideos,
    sub: `近 24 小时上传 ${overview.value?.Recent24Hours.Uploaded ?? 0}`,
    color: '#409eff',
    bg: '#ecf5ff',
    icon: VideoCamera
  },
  {
    label: '可用视频源',
    value: counts.value.ReadyVideos,
    sub: `异常 ${overview.value?.SourceHealth.Abnormal ?? 0}`,
    color: '#67c23a',
    bg: '#f0f9eb',
    icon: CircleCheck
  },
  {
    label: '排队中',
    value: counts.value.PendingVideos,
    sub: '等待转码',
    color: '#e6a23c',
    bg: '#fdf6ec',
    icon: Clock
  },
  {
    label: '转码中',
    value: counts.value.TranscodingVideos,
    sub: `FFmpeg ${metrics.value.ActiveTranscodeJobs}`,
    color: '#409eff',
    bg: '#ecf5ff',
    icon: Loading
  },
  {
    label: '失败任务',
    value: counts.value.FailedVideos,
    sub: `近 24 小时失败 ${overview.value?.Recent24Hours.Failed ?? 0}`,
    color: '#f56c6c',
    bg: '#fef0f0',
    icon: WarningFilled
  },
  {
    label: '存储占用',
    value: formatBytes(storage.value.TotalBytes),
    sub: `HLS ${formatBytes(storage.value.HlsBytes)}`,
    color: '#909399',
    bg: '#f4f4f5',
    icon: Files
  }
])

const transcodeStatusRows = computed(() => [
  { label: '可用源', value: counts.value.ReadyVideos, color: '#67c23a' },
  { label: '排队中', value: counts.value.PendingVideos, color: '#e6a23c' },
  { label: '转码中', value: counts.value.TranscodingVideos, color: '#409eff' },
  { label: '失败', value: counts.value.FailedVideos, color: '#f56c6c' }
])

const storageRows = computed(() => [
  { label: '原始文件', value: storage.value.OriginalBytes, color: '#409eff' },
  { label: 'HLS 输出', value: storage.value.HlsBytes, color: '#67c23a' },
  { label: '封面图', value: storage.value.ThumbnailBytes, color: '#e6a23c' },
  { label: '临时文件', value: storage.value.TempBytes, color: '#909399' }
])

const sourceHealthPercent = computed(() => {
  const health = overview.value?.SourceHealth
  return percent(health?.Available ?? 0, health?.ReadyTotal ?? 0)
})

const systemRows = computed(() => [
  { label: 'CPU', percent: clamp(metrics.value.CpuUsagePercent), display: `${Math.round(metrics.value.CpuUsagePercent)}%` },
  { label: '内存', percent: clamp(metrics.value.MemoryUsagePercent), display: `${formatBytes(metrics.value.UsedMemoryBytes)} / ${formatBytes(metrics.value.TotalMemoryBytes)}` },
  { label: 'GPU', percent: clamp(metrics.value.GpuUsagePercent ?? 0), display: metrics.value.GpuUsagePercent == null ? 'N/A' : `${Math.round(metrics.value.GpuUsagePercent)}%` },
  { label: '磁盘', percent: clamp(metrics.value.DiskUsagePercent), display: `${Math.round(metrics.value.DiskUsagePercent)}%` }
])

const systemTime = computed(() => {
  if (!metrics.value.Timestamp) return '--'
  return new Date(metrics.value.Timestamp).toLocaleTimeString('zh-CN')
})

async function loadOverview() {
  loading.value = true
  try {
    const res = await getDashboardOverview()
    overview.value = res.data
    lastUpdated.value = new Date().toLocaleTimeString('zh-CN')
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '仪表盘数据加载失败')
  } finally {
    loading.value = false
  }
}

async function handleRetry(videoId: string) {
  try {
    await retryTranscode(videoId)
    ElMessage.success('已重新加入转码队列')
    await loadOverview()
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '重试失败')
  }
}

function percent(value: number, total: number): number {
  if (!total || total <= 0) return 0
  return clamp(Math.round((value / total) * 100))
}

function clamp(value: number): number {
  return Math.max(0, Math.min(100, Math.round(value || 0)))
}

function getPercentColor(value: number): string {
  if (value >= 85) return '#f56c6c'
  if (value >= 65) return '#e6a23c'
  return '#409eff'
}

function formatBytes(bytes: number): string {
  if (!bytes || bytes <= 0) return '0 B'
  const units = ['B', 'KB', 'MB', 'GB', 'TB']
  const index = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1)
  const value = bytes / Math.pow(1024, index)
  return `${value.toFixed(index >= 2 ? 1 : 0)} ${units[index]}`
}

function formatDate(dateStr: string): string {
  if (!dateStr) return '--'
  return new Date(dateStr).toLocaleString('zh-CN', {
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit'
  })
}

function getStatusType(status: string): 'success' | 'warning' | 'danger' | 'primary' | 'info' {
  if (status === 'Ready') return 'success'
  if (status === 'Pending') return 'warning'
  if (status === 'Transcoding') return 'primary'
  if (status === 'Failed') return 'danger'
  return 'info'
}

function getStatusLabel(status: string): string {
  const labels: Record<string, string> = {
    Pending: '排队中',
    Transcoding: '转码中',
    Ready: '可用',
    Failed: '失败'
  }
  return labels[status] || status
}

const VideoSummaryList = defineComponent({
  name: 'VideoSummaryList',
  props: {
    items: {
      type: Array as PropType<DashboardVideoSummary[]>,
      required: true
    },
    timeField: {
      type: String as PropType<'CreatedAt' | 'UpdatedAt'>,
      required: true
    },
    emptyText: {
      type: String,
      required: true
    }
  },
  setup(props) {
    return () => props.items.length
      ? h('div', { class: 'video-list' }, props.items.map(item =>
          h('div', { class: 'video-row', key: item.Id }, [
            h('div', { class: 'video-row-main' }, [
              h('span', { class: 'video-row-title', title: item.Title }, item.Title),
              h(ElTag, { size: 'small', type: getStatusType(item.Status), effect: 'light' }, () => getStatusLabel(item.Status))
            ]),
            h('div', { class: 'video-row-meta' }, [
              h('span', item.Uploader || '未知上传人'),
              h('span', item.Category || '未分类'),
              h('span', formatDate(item[props.timeField]))
            ])
          ])
        ))
      : h(ElEmpty, { description: props.emptyText, imageSize: 80 })
  }
})

onMounted(() => {
  loadOverview()
})
</script>

<style scoped>
.dashboard {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  animation: fadeIn 0.3s ease;
}

.dashboard-header {
  display: flex;
  justify-content: space-between;
  gap: var(--space-md);
  align-items: flex-start;
}

.dashboard-header h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: 22px;
  font-weight: 700;
  color: var(--color-text-primary);
  letter-spacing: -0.3px;
}

.dashboard-header p {
  margin: 6px 0 0;
  color: var(--color-text-tertiary);
  font-size: 13px;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  flex-shrink: 0;
}

.updated-at {
  font-size: 12px;
  color: var(--color-text-tertiary);
}

.stat-grid {
  row-gap: var(--space-md);
}

.stat-card {
  border-radius: var(--radius-md);
}

.stat-card :deep(.el-card__body) {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  min-height: 92px;
  padding: var(--space-md);
}

.stat-icon {
  width: 42px;
  height: 42px;
  border-radius: var(--radius-sm);
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  font-size: 22px;
}

.stat-content {
  min-width: 0;
}

.stat-value {
  font-size: 24px;
  line-height: 1.1;
  font-weight: 700;
  color: var(--color-text-primary);
  word-break: break-all;
}

.stat-label {
  margin-top: 5px;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.stat-sub {
  margin-top: 3px;
  color: var(--color-text-tertiary);
  font-size: 12px;
}

.source-alert {
  border-radius: var(--radius-sm);
}

.section-row {
  row-gap: var(--space-md);
}

.section-card {
  height: 100%;
  border-radius: var(--radius-md);
}

.section-card :deep(.el-card__header) {
  padding: 14px 16px;
  border-bottom-color: var(--color-border);
}

.section-card :deep(.el-card__body) {
  padding: var(--space-md);
}

.card-header,
.progress-meta {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-md);
}

.card-header {
  font-weight: 600;
  color: var(--color-text-primary);
  font-size: 14px;
}

.status-list,
.storage-list,
.system-list,
.category-list {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.progress-row {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.progress-meta {
  font-size: 13px;
  color: var(--color-text-secondary);
}

.progress-meta strong {
  color: var(--color-text-primary);
}

.quality-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-md);
}

.quality-item {
  min-height: 72px;
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  gap: 6px;
  background: var(--color-surface);
}

.quality-item span {
  color: var(--color-text-secondary);
  font-size: 13px;
}

.quality-item strong {
  color: var(--color-text-primary);
  font-size: 22px;
  font-family: var(--font-display);
}

.source-health {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.table-card :deep(.el-card__body) {
  min-height: 250px;
}

.gpu-name {
  margin-top: var(--space-md);
  color: var(--color-text-tertiary);
  font-size: 12px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.video-list {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.video-row {
  padding-bottom: var(--space-sm);
  border-bottom: 1px solid var(--color-border);
}

.video-row:last-child {
  padding-bottom: 0;
  border-bottom: 0;
}

.video-row-main {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-sm);
}

.video-row-title {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 14px;
  color: var(--color-text-primary);
  font-weight: 500;
}

.video-row-meta {
  display: flex;
  gap: var(--space-sm);
  margin-top: 6px;
  color: var(--color-text-tertiary);
  font-size: 12px;
}

.video-row-meta span {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

@media (max-width: 768px) {
  .dashboard-header,
  .header-actions {
    align-items: flex-start;
    flex-direction: column;
  }

  .quality-grid {
    grid-template-columns: 1fr;
  }
}
</style>
