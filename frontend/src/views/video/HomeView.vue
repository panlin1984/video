<template>
  <div class="home">
    <!-- Page Header -->
    <div class="page-header">
      <h1 class="page-title">
        <span>视频库</span>
        <span class="page-count" v-if="total > 0">共 {{ total }} 个视频</span>
      </h1>
      <p class="page-subtitle">浏览、搜索、发现精彩内容</p>
    </div>

    <!-- Filter Bar -->
    <div class="filter-bar">
      <div class="filter-row">
        <div class="filter-search">
          <el-input
            v-model="query.Search"
            placeholder="搜索视频标题..."
            clearable
            class="filter-input"
            @keyup.enter="fetchVideos"
            @clear="fetchVideos"
          >
            <template #prefix>
              <el-icon><Search /></el-icon>
            </template>
          </el-input>
        </div>
        <div class="filter-selects">
          <el-select
            v-model="query.CategoryId"
            placeholder="全部分类"
            clearable
            class="filter-select"
            @change="fetchVideos"
          >
            <el-option :value="null" label="全部分类" />
            <el-option
              v-for="cat in categories"
              :key="cat.Id"
              :label="cat.Name"
              :value="cat.Id"
            />
          </el-select>
          <el-select v-model="query.SortBy" class="filter-select" @change="fetchVideos">
            <el-option value="Date" label="最新发布" />
            <el-option value="Views" label="最多观看" />
            <el-option value="Title" label="按标题" />
          </el-select>
          <el-select v-model="query.SortOrder" class="filter-select filter-select--narrow" @change="fetchVideos">
            <el-option value="Desc" label="降序" />
            <el-option value="Asc" label="升序" />
          </el-select>
        </div>
      </div>
    </div>

    <!-- Loading -->
    <div v-if="loading" class="loading-grid">
      <div v-for="i in 8" :key="i" class="skeleton-card">
        <div class="skeleton-thumb skeleton-shimmer" />
        <div class="skeleton-body">
          <div class="skeleton-line skeleton-shimmer" style="width: 80%" />
          <div class="skeleton-line skeleton-shimmer" style="width: 50%" />
          <div class="skeleton-line skeleton-shimmer" style="width: 35%" />
        </div>
      </div>
    </div>

    <!-- Empty -->
    <div v-else-if="videos.length === 0" class="empty-state">
      <div class="empty-icon">
        <svg width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2" stroke-linecap="round" stroke-linejoin="round">
          <polygon points="23 7 16 12 23 17 23 7" />
          <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
          <line x1="1" y1="1" x2="23" y2="23" />
        </svg>
      </div>
      <h3 class="empty-title">暂无视频</h3>
      <p class="empty-desc">还没有上传任何视频，开始上传第一个吧</p>
    </div>

    <!-- Video Grid -->
    <div v-else class="video-grid stagger-children">
      <VideoCard
        v-for="video in videos"
        :key="video.Id"
        :video="video"
      />
    </div>

    <!-- Pagination -->
    <div v-if="total > 0" class="pagination-wrapper">
      <el-pagination
        v-model:current-page="query.Page"
        :page-size="query.PageSize"
        :total="total"
        layout="prev, pager, next, total"
        background
        @current-change="fetchVideos"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { Search } from '@element-plus/icons-vue'
import { getVideos } from '@/api/videos'
import { getCategories } from '@/api/categories'
import type { VideoListItem, CategoryDto, VideoQueryParams } from '@/types/api'
import VideoCard from '@/components/common/VideoCard.vue'
import { ElMessage } from 'element-plus'

const router = useRouter()
const loading = ref(false)
const videos = ref<VideoListItem[]>([])
const categories = ref<CategoryDto[]>([])
const total = ref(0)

const query = ref<VideoQueryParams>({
  Search: '',
  CategoryId: null,
  SortBy: 'Date',
  SortOrder: 'Desc',
  Page: 1,
  PageSize: 20
})

async function fetchVideos() {
  loading.value = true
  try {
    const res = await getVideos(query.value)
    videos.value = res.data.Items
    total.value = res.data.Total
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '获取视频列表失败')
  } finally {
    loading.value = false
  }
}

async function fetchCategories() {
  try {
    const res = await getCategories()
    categories.value = res.data
  } catch {}
}

onMounted(() => {
  fetchCategories()
  fetchVideos()
})
</script>

<style scoped>
.home {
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
  display: flex;
  align-items: baseline;
  gap: var(--space-md);
  letter-spacing: -0.5px;
}

.page-count {
  font-size: 14px;
  font-weight: 400;
  color: var(--color-text-tertiary);
  font-family: var(--font-body);
}

.page-subtitle {
  margin: 0;
  color: var(--color-text-tertiary);
  font-size: 14px;
}

/* ===== Filter Bar ===== */
.filter-bar {
  margin-bottom: var(--space-xl);
  padding: var(--space-md);
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-md);
}

.filter-row {
  display: flex;
  gap: var(--space-md);
  align-items: center;
  flex-wrap: wrap;
}

.filter-search {
  flex: 1;
  min-width: 200px;
}

.filter-input {
  width: 100%;
}

.filter-selects {
  display: flex;
  gap: var(--space-sm);
  flex-wrap: wrap;
}

.filter-select {
  width: 140px;
}

.filter-select--narrow {
  width: 100px;
}

/* ===== Loading Skeleton ===== */
.loading-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: var(--space-lg);
  margin-bottom: var(--space-xl);
}

.skeleton-card {
  border-radius: var(--radius-md);
  overflow: hidden;
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
}

.skeleton-thumb {
  width: 100%;
  aspect-ratio: 16 / 9;
}

.skeleton-body {
  padding: var(--space-md);
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.skeleton-line {
  height: 14px;
  border-radius: var(--radius-xs);
}

/* ===== Empty State ===== */
.empty-state {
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

/* ===== Video Grid ===== */
.video-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: var(--space-lg);
  margin-bottom: var(--space-xl);
}

/* ===== Pagination ===== */
.pagination-wrapper {
  display: flex;
  justify-content: center;
  padding: var(--space-xl) 0;
}

.pagination-wrapper :deep(.el-pagination) {
  --el-pagination-button-color: var(--color-text-secondary);
  --el-pagination-button-bg-color: var(--color-surface);
  --el-pagination-hover-color: var(--color-text-primary);
  --el-pagination-hover-bg-color: var(--color-surface-hover);
  --el-pagination-button-disabled-color: var(--color-text-tertiary);
  --el-pagination-button-width: 36px;
  --el-pagination-button-height: 36px;
  font-weight: 500;
}

.pagination-wrapper :deep(.el-pagination button) {
  border-radius: var(--radius-sm);
}

.pagination-wrapper :deep(.el-pager li) {
  border-radius: var(--radius-sm);
  font-size: 13px;
  min-width: 36px;
  height: 36px;
  line-height: 36px;
}

.pagination-wrapper :deep(.el-pager li.is-active) {
  background: var(--color-accent);
  color: white;
  font-weight: 600;
}
</style>
