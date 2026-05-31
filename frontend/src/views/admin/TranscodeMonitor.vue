<template>
  <div class="transcode-monitor">
    <!-- System Resource Cards -->
    <h3 class="section-title">系统资源</h3>
    <el-row :gutter="16" class="metrics-row">
      <!-- CPU -->
      <el-col :span="6">
        <el-card shadow="hover" class="metric-card">
          <div class="metric-header">
            <el-icon :size="20" color="#409eff"><Monitor /></el-icon>
            <span>CPU 使用率</span>
          </div>
          <div class="metric-value">{{ metrics?.CpuUsagePercent ?? 0 }}%</div>
          <el-progress
            :percentage="Math.round(metrics?.CpuUsagePercent ?? 0)"
            :stroke-width="10"
            :color="getPercentColor(metrics?.CpuUsagePercent ?? 0)"
            :show-text="false"
          />
          <div class="metric-sub">FFmpeg 进程: {{ metrics?.ActiveTranscodeJobs ?? 0 }}</div>
        </el-card>
      </el-col>

      <!-- Memory -->
      <el-col :span="6">
        <el-card shadow="hover" class="metric-card">
          <div class="metric-header">
            <el-icon :size="20" color="#67c23a"><Coin /></el-icon>
            <span>内存</span>
          </div>
          <div class="metric-value">{{ metrics?.MemoryUsagePercent ?? 0 }}%</div>
          <el-progress
            :percentage="Math.round(metrics?.MemoryUsagePercent ?? 0)"
            :stroke-width="10"
            :color="getPercentColor(metrics?.MemoryUsagePercent ?? 0)"
            :show-text="false"
          />
          <div class="metric-sub">{{ formatBytes(metrics?.UsedMemoryBytes ?? 0) }} / {{ formatBytes(metrics?.TotalMemoryBytes ?? 0) }}</div>
        </el-card>
      </el-col>

      <!-- GPU -->
      <el-col :span="6">
        <el-card shadow="hover" class="metric-card">
          <div class="metric-header">
            <el-icon :size="20" color="#e6a23c"><VideoCamera /></el-icon>
            <span>GPU</span>
          </div>
          <div v-if="metrics?.GpuUsagePercent != null" class="metric-value">{{ Math.round(metrics.GpuUsagePercent) }}%</div>
          <div v-else class="metric-value na">N/A</div>
          <el-progress
            v-if="metrics?.GpuUsagePercent != null"
            :percentage="Math.round(metrics.GpuUsagePercent)"
            :stroke-width="10"
            :color="getPercentColor(metrics.GpuUsagePercent)"
            :show-text="false"
          />
          <div v-else class="metric-sub na">未检测到 NVIDIA GPU</div>
          <div v-if="metrics?.GpuName && metrics.GpuName !== 'N/A'" class="metric-sub gpu-name">{{ metrics.GpuName }}</div>
          <div v-if="metrics?.GpuMemoryUsedMB != null" class="metric-sub">
            {{ Math.round(metrics.GpuMemoryUsedMB) }} MB / {{ Math.round(metrics.GpuMemoryTotalMB ?? 0) }} MB
          </div>
        </el-card>
      </el-col>

      <!-- Disk -->
      <el-col :span="6">
        <el-card shadow="hover" class="metric-card">
          <div class="metric-header">
            <el-icon :size="20" color="#f56c6c"><Files /></el-icon>
            <span>磁盘</span>
          </div>
          <div class="metric-value">{{ metrics?.DiskUsagePercent ?? 0 }}%</div>
          <el-progress
            :percentage="Math.round(metrics?.DiskUsagePercent ?? 0)"
            :stroke-width="10"
            :color="getPercentColor(metrics?.DiskUsagePercent ?? 0)"
            :show-text="false"
          />
          <div class="metric-sub">{{ formatBytes((metrics?.DiskTotalBytes ?? 0) - (metrics?.DiskFreeBytes ?? 0)) }} / {{ formatBytes(metrics?.DiskTotalBytes ?? 0) }}</div>
        </el-card>
      </el-col>
    </el-row>

    <div class="metrics-footer">
      <el-text type="info" size="small">
        最后更新: {{ metrics?.Timestamp ? new Date(metrics.Timestamp).toLocaleTimeString() : '--' }}
        <el-divider direction="vertical" />
        <el-tag :type="signalrConnected ? 'success' : 'danger'" size="small" effect="plain" round>
          {{ signalrConnected ? 'SignalR 已连接' : 'SignalR 未连接' }}
        </el-tag>
      </el-text>
    </div>

    <!-- Transcode Queue -->
    <el-divider />

    <!-- Active Transcoding -->
    <h3 class="section-title">
      <el-badge :value="queueStatus.ActiveCount || undefined" :max="99" type="primary">
        正在转码
      </el-badge>
    </h3>

    <div v-if="queueStatus.ActiveVideos?.length === 0" class="empty-state">
      <el-empty description="暂无正在转码的视频" :image-size="60" />
    </div>

    <el-row v-else :gutter="16">
      <el-col v-for="video in queueStatus.ActiveVideos" :key="video.Id" :span="24">
        <el-card shadow="hover" class="transcode-card active">
          <div class="transcode-card-header">
            <div class="transcode-title">
              <el-icon class="spin-icon"><Loading /></el-icon>
              <span>{{ video.Title }}</span>
              <el-tag size="small" type="primary">{{ video.Uploader }}</el-tag>
            </div>
            <div class="transcode-time">
              {{ formatDuration(video.UpdatedAt) }}
            </div>
          </div>
          <div class="transcode-tasks">
            <div v-for="task in video.Tasks" :key="task.Quality" class="quality-row">
              <span class="quality-label">{{ task.Quality }}</span>
              <el-progress
                :percentage="getVideoProgress(video.Id, task.Quality)"
                :stroke-width="14"
                :color="getProgressColor(getVideoProgress(video.Id, task.Quality))"
                class="quality-progress"
              >
                <span class="progress-text">{{ getVideoProgress(video.Id, task.Quality) }}%</span>
              </el-progress>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- Pending Queue -->
    <el-divider />
    <h3 class="section-title">
      <el-badge :value="queueStatus.QueueLength || undefined" :max="99" type="warning">
        等待队列
      </el-badge>
    </h3>

    <div v-if="queueStatus.PendingVideos?.length === 0" class="empty-state">
      <el-empty description="队列为空" :image-size="60" />
    </div>

    <el-table v-else :data="queueStatus.PendingVideos" stripe style="width: 100%" size="small">
      <el-table-column prop="QueuePosition" label="位置" width="80" />
      <el-table-column prop="Title" label="视频标题" />
      <el-table-column prop="Uploader" label="上传者" width="120" />
      <el-table-column prop="CreatedAt" label="加入时间" width="180">
        <template #default="{ row }">
          {{ new Date(row.CreatedAt).toLocaleString() }}
        </template>
      </el-table-column>
    </el-table>

    <!-- Failed Videos -->
    <el-divider />
    <h3 class="section-title">
      <el-badge :value="queueStatus.FailedVideos?.length || undefined" type="danger">
        转码失败
      </el-badge>
    </h3>

    <div v-if="queueStatus.FailedVideos?.length === 0" class="empty-state">
      <el-empty description="没有失败的任务" :image-size="60" />
    </div>

    <el-table v-else :data="queueStatus.FailedVideos" stripe style="width: 100%" size="small">
      <el-table-column prop="Title" label="视频标题" />
      <el-table-column prop="Uploader" label="上传者" width="120" />
      <el-table-column label="错误信息">
        <template #default="{ row }">
          <el-text type="danger" size="small">
            {{ row.ErrorMessages?.length > 0 ? row.ErrorMessages[0] : '未知错误' }}
          </el-text>
        </template>
      </el-table-column>
      <el-table-column prop="UpdatedAt" label="失败时间" width="180">
        <template #default="{ row }">
          {{ new Date(row.UpdatedAt).toLocaleString() }}
        </template>
      </el-table-column>
      <el-table-column label="操作" width="80">
        <template #default="{ row }">
          <el-button size="small" type="primary" text @click="retryTranscode(row.Id)">重试</el-button>
        </template>
      </el-table-column>
    </el-table>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue'
import { Monitor, Coin, VideoCamera, Files, Loading } from '@element-plus/icons-vue'
import { ElMessage } from 'element-plus'
import { getTranscodeQueue, getSystemMetrics, retryTranscode as retryTranscodeApi } from '@/api/admin'
import { transcodeHub } from '@/api/signalr'
import type { SystemMetrics, TranscodeQueueStatus } from '@/types/api'

const metrics = ref<SystemMetrics | null>(null)
const queueStatus = ref<TranscodeQueueStatus>({ ActiveVideos: [], PendingVideos: [], FailedVideos: [], QueueLength: 0, ActiveCount: 0 })
const signalrConnected = ref(false)

const realtimeProgress = ref<Record<string, Record<string, number>>>({})

let metricsTimer: ReturnType<typeof setInterval> | null = null
let queueTimer: ReturnType<typeof setInterval> | null = null

function getVideoProgress(videoId: string, quality: string): number {
  const videoProgress = realtimeProgress.value[videoId]
  if (videoProgress && videoProgress[quality] !== undefined) {
    return videoProgress[quality]
  }
  return 0
}

function getPercentColor(pct: number): string {
  if (pct > 85) return '#f56c6c'
  if (pct > 60) return '#e6a23c'
  return '#409eff'
}

function getProgressColor(pct: number): string {
  if (pct >= 100) return '#67c23a'
  if (pct > 80) return '#409eff'
  if (pct > 30) return '#e6a23c'
  return '#f56c6c'
}

function formatBytes(bytes: number): string {
  if (bytes === 0) return '0 B'
  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB', 'TB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i]
}

function formatDuration(dateStr?: string): string {
  if (!dateStr) return ''
  const start = new Date(dateStr)
  const now = new Date()
  const diff = Math.floor((now.getTime() - start.getTime()) / 1000)
  if (diff < 60) return `${diff}秒前`
  if (diff < 3600) return `${Math.floor(diff / 60)}分${diff % 60}秒前`
  return `${Math.floor(diff / 3600)}时${Math.floor((diff % 3600) / 60)}分前`
}

async function fetchMetrics() {
  try {
    const res = await getSystemMetrics()
    metrics.value = res.data
  } catch {}
}

async function fetchQueue() {
  try {
    const res = await getTranscodeQueue()
    queueStatus.value = res.data
    for (const video of res.data.ActiveVideos) {
      await transcodeHub.joinVideoGroup(video.Id)
    }
  } catch {}
}

async function retryTranscode(videoId: string) {
  try {
    await retryTranscodeApi(videoId)
    ElMessage.success('已重新加入转码队列')
    await fetchQueue()
  } catch {
    ElMessage.error('重试失败')
  }
}

function onProgress(data: { videoId: string; quality: string; percent: number }) {
  if (!realtimeProgress.value[data.videoId]) {
    realtimeProgress.value[data.videoId] = {}
  }
  realtimeProgress.value[data.videoId][data.quality] = data.percent
}

function onCompleted(data: { videoId: string; status: string }) {
  if (data.status === 'Ready') {
    ElMessage.success({ message: `视频转码完成`, duration: 3000 })
  } else {
    ElMessage.error({ message: `视频转码失败`, duration: 5000 })
  }
  delete realtimeProgress.value[data.videoId]
  fetchQueue()
}

onMounted(async () => {
  await fetchMetrics()
  await fetchQueue()

  try {
    await transcodeHub.connect()
    signalrConnected.value = transcodeHub.isConnected
    transcodeHub.onProgress(onProgress)
    transcodeHub.onCompleted(onCompleted)
  } catch {
    console.warn('Failed to connect SignalR, falling back to polling')
  }

  metricsTimer = setInterval(fetchMetrics, 3000)
  queueTimer = setInterval(fetchQueue, 5000)
})

onUnmounted(async () => {
  if (metricsTimer) clearInterval(metricsTimer)
  if (queueTimer) clearInterval(queueTimer)
  transcodeHub.offProgress(onProgress)
  transcodeHub.offCompleted(onCompleted)
  transcodeHub.disconnect()
})
</script>

<style scoped>
.transcode-monitor {
  padding: 0;
  animation: fadeIn 0.3s ease;
}

.section-title {
  font-family: var(--font-display);
  font-size: 16px;
  font-weight: 600;
  margin-bottom: var(--space-md);
  color: var(--color-text-primary);
  letter-spacing: -0.2px;
}

.metrics-row {
  margin-bottom: var(--space-md);
}

.metric-card {
  text-align: center;
  border-radius: var(--radius-md);
}

.metric-card :deep(.el-card__body) {
  padding: var(--space-md);
}

.metric-header {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  font-size: 14px;
  color: var(--color-text-secondary);
  margin-bottom: var(--space-sm);
}

.metric-value {
  font-family: var(--font-display);
  font-size: 28px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin-bottom: var(--space-sm);
}

.metric-value.na {
  font-size: 22px;
  color: var(--color-text-tertiary);
}

.metric-sub {
  font-size: 12px;
  color: var(--color-text-tertiary);
  margin-top: 6px;
}

.metric-sub.na {
  color: var(--color-text-tertiary);
  opacity: 0.6;
}

.gpu-name {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.metrics-footer {
  text-align: right;
  margin-top: var(--space-xs);
  margin-bottom: var(--space-sm);
}

.transcode-card {
  margin-bottom: var(--space-md);
  border-radius: var(--radius-md);
}

.transcode-card.active {
  border-left: 4px solid var(--color-accent);
}

.transcode-card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: var(--space-md);
}

.transcode-title {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  font-weight: 600;
  font-size: 14px;
  color: var(--color-text-primary);
}

.spin-icon {
  animation: spin 1.5s linear infinite;
  color: var(--color-accent);
}

.transcode-time {
  font-size: 12px;
  color: var(--color-text-tertiary);
}

.transcode-tasks {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.quality-row {
  display: flex;
  align-items: center;
  gap: var(--space-md);
}

.quality-label {
  font-family: var(--font-mono);
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-secondary);
  width: 50px;
  flex-shrink: 0;
}

.quality-progress {
  flex: 1;
}

.progress-text {
  font-size: 12px;
  font-weight: 600;
}

.empty-state {
  padding: var(--space-xl) 0;
}

:deep(.el-divider) {
  margin: var(--space-lg) 0;
  border-color: var(--color-border);
}
</style>
