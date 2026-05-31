<template>
  <div class="detail-page">
    <!-- Loading -->
    <div v-if="loading" class="detail-loading">
      <div class="skeleton-player skeleton-shimmer" />
      <div class="skeleton-body">
        <div class="skeleton-line skeleton-shimmer" style="width: 60%; height: 24px; margin-bottom: 12px" />
        <div class="skeleton-line skeleton-shimmer" style="width: 40%; height: 14px; margin-bottom: 8px" />
        <div class="skeleton-line skeleton-shimmer" style="width: 100%; height: 14px" />
      </div>
    </div>

    <!-- Not found -->
    <div v-else-if="!video" class="detail-empty">
      <div class="empty-icon">
        <svg width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2" stroke-linecap="round" stroke-linejoin="round">
          <circle cx="11" cy="11" r="8" />
          <line x1="21" y1="21" x2="16.65" y2="16.65" />
          <line x1="11" y1="8" x2="11" y2="14" />
          <line x1="8" y1="11" x2="14" y2="11" />
        </svg>
      </div>
      <h3 class="empty-title">视频不存在</h3>
      <p class="empty-desc">该视频可能已被删除或链接无效</p>
    </div>

    <!-- Video content -->
    <div v-else class="detail-content">
      <!-- Player Section -->
      <div class="player-section">
        <div class="player-wrapper">
          <VideoPlayer
            v-if="masterUrl"
            :src="masterUrl"
            :poster="video.ThumbnailUrl || undefined"
          />
          <div v-else class="player-placeholder">
            <div class="placeholder-content">
              <div class="placeholder-icon">
                <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">
                  <polygon points="23 7 16 12 23 17 23 7" />
                  <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
                </svg>
              </div>
              <h3 class="placeholder-title">{{ statusTitle }}</h3>
              <p class="placeholder-desc">{{ statusSubTitle }}</p>
            </div>
          </div>
        </div>
      </div>

      <!-- Info Section -->
      <div class="info-section">
        <div class="info-main">
          <h1 class="video-title">{{ video.Title }}</h1>
          <div class="video-meta">
            <span class="meta-item">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
                <circle cx="12" cy="12" r="3" />
              </svg>
              {{ formatNumber(video.ViewCount) }} 次观看
            </span>
            <span class="meta-sep">·</span>
            <span class="meta-item">{{ formatDate(video.CreatedAt) }}</span>
            <span v-if="video.CategoryName">
              <span class="meta-sep">·</span>
              <span class="meta-item">{{ video.CategoryName }}</span>
            </span>
          </div>

          <!-- Uploader row -->
          <div class="uploader-row">
            <div class="uploader-avatar">{{ video.Uploader.Username.charAt(0).toUpperCase() }}</div>
            <div class="uploader-info">
              <div class="uploader-name">{{ video.Uploader.Username }}</div>
              <div class="uploader-role">{{ video.Uploader.Role === 'Admin' ? '管理员' : '用户' }}</div>
            </div>
          </div>

          <!-- Description -->
          <div v-if="video.Description" class="desc-section">
            <h3 class="section-label">描述</h3>
            <p class="video-desc">{{ video.Description }}</p>
          </div>

          <!-- Transcode Progress -->
          <div v-if="video.Status === 'Transcoding' && video.TranscodeTasks?.length" class="transcode-section">
            <h3 class="section-label">转码进度</h3>
            <div class="transcode-tasks">
              <div v-for="task in video.TranscodeTasks" :key="task.Quality" class="task-row">
                <span class="task-quality">{{ task.Quality }}</span>
                <el-progress
                  :percentage="task.Progress"
                  :status="task.Status === 'Done' ? 'success' : task.Status === 'Failed' ? 'exception' : undefined"
                  :stroke-width="10"
                  style="flex:1; margin: 0 12px"
                />
                <span :class="['task-status', task.Status === 'Failed' ? 'task-status--failed' : '']">
                  {{ task.Status === 'Done' ? '完成' : task.Status === 'Failed' ? '失败' : '转码中' }}
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { getVideo, recordView } from '@/api/videos'
import type { VideoDetail } from '@/types/api'
import VideoPlayer from '@/components/common/VideoPlayer.vue'
import { ElMessage } from 'element-plus'

const route = useRoute()
const loading = ref(true)
const video = ref<VideoDetail | null>(null)

const masterUrl = computed(() => {
  return video.value?.PlayUrls?.Master || null
})

const statusTitle = computed(() => {
  if (!video.value) return ''
  const s = video.value.Status
  if (s === 'Pending') return '等待转码中'
  if (s === 'Transcoding') return '正在转码中'
  if (s === 'Failed') return '转码失败'
  return '无法播放'
})

const statusSubTitle = computed(() => {
  if (!video.value) return ''
  const s = video.value.Status
  if (s === 'Pending') return '视频已上传，等待转码队列处理...'
  if (s === 'Transcoding') return '正在转码中，请稍候...'
  if (s === 'Failed') return video.value.TranscodeTasks?.[0]?.ErrorMessage || '转码失败，请联系管理员'
  return ''
})

function formatNumber(n: number): string {
  if (n >= 10000) return (n / 10000).toFixed(1) + '万'
  return n.toString()
}

function formatDate(s: string): string {
  return new Date(s).toLocaleDateString('zh-CN')
}

async function loadVideo() {
  loading.value = true
  try {
    const res = await getVideo(route.params.id as string)
    video.value = res.data
    if (res.data.Status === 'Ready') {
      recordView(route.params.id as string).catch(() => {})
    }
  } catch (err: any) {
    if (err.response?.status === 404) {
      video.value = null
    } else {
      ElMessage.error('加载视频失败')
    }
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadVideo()
})
</script>

<style scoped>
.detail-page {
  animation: fadeIn 0.3s ease;
}

/* ===== Loading ===== */
.detail-loading {
  max-width: 900px;
  margin: 0 auto;
}

.skeleton-player {
  width: 100%;
  aspect-ratio: 16 / 9;
  border-radius: var(--radius-md);
  margin-bottom: var(--space-xl);
}

.skeleton-body {
  padding: 0 var(--space-sm);
}

.skeleton-line {
  border-radius: var(--radius-xs);
}

/* ===== Empty ===== */
.detail-empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: var(--space-3xl) 0;
  text-align: center;
}

.empty-icon {
  color: var(--color-text-tertiary);
  opacity: 0.4;
  margin-bottom: var(--space-lg);
}

.empty-title {
  font-family: var(--font-display);
  font-size: 20px;
  font-weight: 600;
  color: var(--color-text-secondary);
  margin: 0 0 var(--space-sm);
}

.empty-desc {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

/* ===== Content Layout ===== */
.detail-content {
  max-width: 900px;
  margin: 0 auto;
}

/* ===== Player ===== */
.player-section {
  margin-bottom: var(--space-xl);
}

.player-wrapper {
  background: #000;
  border-radius: var(--radius-md);
  overflow: hidden;
  box-shadow: var(--shadow-lg);
}

.player-placeholder {
  aspect-ratio: 16 / 9;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(135deg, #0a0a14, #151528);
}

.placeholder-content {
  text-align: center;
  padding: var(--space-xl);
}

.placeholder-icon {
  color: var(--color-text-tertiary);
  opacity: 0.3;
  margin-bottom: var(--space-lg);
}

.placeholder-title {
  font-family: var(--font-display);
  font-size: 18px;
  font-weight: 600;
  color: var(--color-text-secondary);
  margin: 0 0 var(--space-sm);
}

.placeholder-desc {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

/* ===== Info ===== */
.info-section {
  margin-bottom: var(--space-2xl);
}

.info-main {
  padding: 0;
}

.video-title {
  font-family: var(--font-display);
  font-size: 24px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-sm);
  letter-spacing: -0.3px;
  line-height: 1.3;
}

.video-meta {
  display: flex;
  align-items: center;
  gap: 4px;
  font-size: 13px;
  color: var(--color-text-tertiary);
  margin-bottom: var(--space-lg);
  flex-wrap: wrap;
}

.meta-item {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.meta-item svg {
  opacity: 0.5;
}

.meta-sep {
  color: var(--color-text-tertiary);
  opacity: 0.4;
  margin: 0 2px;
}

/* Uploader */
.uploader-row {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  margin-bottom: var(--space-lg);
  padding-bottom: var(--space-lg);
  border-bottom: 1px solid var(--color-border);
}

.uploader-avatar {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background: var(--color-accent);
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  font-weight: 600;
  font-size: 16px;
  font-family: var(--font-display);
  flex-shrink: 0;
}

.uploader-info {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.uploader-name {
  font-weight: 500;
  font-size: 14px;
  color: var(--color-text-primary);
}

.uploader-role {
  font-size: 12px;
  color: var(--color-text-tertiary);
}

/* Section labels */
.section-label {
  font-family: var(--font-display);
  font-size: 14px;
  font-weight: 600;
  color: var(--color-text-secondary);
  margin: 0 0 var(--space-md);
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

/* Description */
.desc-section {
  margin-bottom: var(--space-lg);
}

.video-desc {
  background: var(--color-surface);
  padding: var(--space-md) var(--space-lg);
  border-radius: var(--radius-sm);
  font-size: 14px;
  line-height: 1.7;
  color: var(--color-text-secondary);
  margin: 0;
  border: 1px solid var(--color-border);
}

/* Transcode */
.transcode-section {
  margin-top: var(--space-lg);
}

.transcode-tasks {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.task-row {
  display: flex;
  align-items: center;
  padding: var(--space-sm) var(--space-md);
  background: var(--color-surface);
  border-radius: var(--radius-sm);
  border: 1px solid var(--color-border);
}

.task-quality {
  font-family: var(--font-mono);
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text-secondary);
  min-width: 50px;
}

.task-status {
  font-size: 12px;
  color: var(--color-text-tertiary);
  min-width: 50px;
  text-align: right;
}

.task-status--failed {
  color: var(--color-danger);
}
</style>
