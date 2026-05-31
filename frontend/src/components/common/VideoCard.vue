<template>
  <div class="video-card" @click="goDetail">
    <!-- Thumbnail -->
    <div class="card-thumb">
      <el-image
        :src="thumbUrl"
        fit="cover"
        class="thumb-img"
        :preview="false"
      >
        <template #error>
          <div class="thumb-fallback">
            <svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">
              <polygon points="23 7 16 12 23 17 23 7" />
              <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
            </svg>
            <span class="fallback-title">{{ video.Title?.charAt(0) }}</span>
          </div>
        </template>
      </el-image>

      <!-- Overlay gradient -->
      <div class="thumb-overlay" />

      <!-- Duration badge -->
      <span v-if="durationStr" class="badge-duration">{{ durationStr }}</span>

      <!-- Status badge -->
      <span v-if="video.Status !== 'Ready'" :class="['badge-status', `badge-status--${video.Status.toLowerCase()}`]">
        {{ statusLabel }}
      </span>

      <!-- Play icon on hover -->
      <div class="play-overlay">
        <div class="play-circle">
          <svg width="18" height="18" viewBox="0 0 24 24" fill="currentColor">
            <polygon points="8,5 19,12 8,19" />
          </svg>
        </div>
      </div>
    </div>

    <!-- Info -->
    <div class="card-body">
      <h3 class="card-title">{{ video.Title }}</h3>
      <div class="card-meta">
        <span class="meta-views">{{ formatViews(video.ViewCount) }} 次观看</span>
        <span v-if="video.CategoryName" class="meta-dot">·</span>
        <span v-if="video.CategoryName" class="meta-category">{{ video.CategoryName }}</span>
      </div>
      <div class="card-uploader">
        <div class="uploader-avatar">{{ video.UploaderName?.charAt(0).toUpperCase() }}</div>
        <span class="uploader-name">{{ video.UploaderName }}</span>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import type { VideoListItem } from '@/types/api'
import { StatusLabel } from '@/types/enums'

const props = defineProps<{
  video: VideoListItem
}>()

const router = useRouter()

const durationStr = computed(() => {
  const d = props.video.Duration
  if (!d) return ''
  const mins = Math.floor(d / 60)
  const secs = d % 60
  return `${mins}:${secs.toString().padStart(2, '0')}`
})

const statusLabel = computed(() => StatusLabel[props.video.Status] || props.video.Status)

const thumbUrl = computed(() => {
  return props.video.ThumbnailUrl || ''
})

function formatViews(n: number): string {
  if (n >= 10000) return (n / 10000).toFixed(1) + '万'
  if (n >= 1000) return (n / 1000).toFixed(1) + 'k'
  return n.toString()
}

function goDetail() {
  router.push(`/video/${props.video.Id}`)
}
</script>

<style scoped>
.video-card {
  cursor: pointer;
  border-radius: var(--radius-md);
  overflow: hidden;
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  transition: all var(--transition-base);
  position: relative;
}

.video-card:hover {
  transform: translateY(-4px);
  border-color: var(--color-border-hover);
  box-shadow: var(--shadow-lg), var(--shadow-glow-sm);
}

/* ===== Thumbnail ===== */
.card-thumb {
  position: relative;
  width: 100%;
  aspect-ratio: 16 / 9;
  overflow: hidden;
  background: var(--color-bg-tertiary);
}

.thumb-img {
  width: 100%;
  height: 100%;
  transition: transform var(--transition-slow);
}

.video-card:hover .thumb-img {
  transform: scale(1.06);
}

.thumb-fallback {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  background: linear-gradient(135deg, var(--color-bg-tertiary), var(--color-bg-secondary));
  color: var(--color-text-tertiary);
}

.fallback-title {
  font-family: var(--font-display);
  font-size: 18px;
  font-weight: 700;
  color: var(--color-text-secondary);
  opacity: 0.5;
}

/* Overlay gradient */
.thumb-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(
    to bottom,
    transparent 60%,
    rgba(0, 0, 0, 0.4) 100%
  );
  pointer-events: none;
}

/* Play overlay (on hover) */
.play-overlay {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transition: opacity var(--transition-base);
  background: rgba(0, 0, 0, 0.2);
}

.video-card:hover .play-overlay {
  opacity: 1;
}

.play-circle {
  width: 44px;
  height: 44px;
  border-radius: 50%;
  background: rgba(99, 102, 241, 0.9);
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  transition: transform var(--transition-bounce);
  transform: scale(0.85);
}

.video-card:hover .play-circle {
  transform: scale(1);
}

/* Badges */
.badge-duration {
  position: absolute;
  bottom: 8px;
  right: 8px;
  background: rgba(0, 0, 0, 0.75);
  backdrop-filter: blur(4px);
  color: #fff;
  font-size: 11px;
  font-weight: 500;
  padding: 2px 8px;
  border-radius: var(--radius-xs);
  font-variant-numeric: tabular-nums;
}

.badge-status {
  position: absolute;
  top: 8px;
  left: 8px;
  font-size: 10px;
  font-weight: 600;
  padding: 2px 10px;
  border-radius: var(--radius-full);
  color: #fff;
  text-transform: uppercase;
  letter-spacing: 0.3px;
  backdrop-filter: blur(4px);
}

.badge-status--pending {
  background: rgba(245, 158, 11, 0.85);
}

.badge-status--transcoding {
  background: rgba(59, 130, 246, 0.85);
}

.badge-status--ready {
  background: rgba(16, 185, 129, 0.85);
}

.badge-status--failed {
  background: rgba(239, 68, 68, 0.85);
}

/* ===== Card Body ===== */
.card-body {
  padding: var(--space-md);
}

.card-title {
  font-family: var(--font-display);
  font-size: 14px;
  font-weight: 600;
  margin: 0 0 var(--space-xs);
  line-height: 1.4;
  color: var(--color-text-primary);
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.card-meta {
  display: flex;
  align-items: center;
  gap: 4px;
  font-size: 12px;
  color: var(--color-text-tertiary);
  margin-bottom: var(--space-sm);
}

.meta-dot {
  color: var(--color-text-tertiary);
}

.card-uploader {
  display: flex;
  align-items: center;
  gap: 8px;
}

.uploader-avatar {
  width: 24px;
  height: 24px;
  border-radius: 50%;
  background: var(--color-surface);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 11px;
  font-weight: 600;
  color: var(--color-text-secondary);
  flex-shrink: 0;
}

.uploader-name {
  font-size: 12px;
  color: var(--color-text-secondary);
}
</style>
