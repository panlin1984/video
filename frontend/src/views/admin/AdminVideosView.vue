<template>
  <div class="admin-videos">
    <!-- 搜索与筛选 -->
    <el-card class="filter-card" shadow="never">
      <el-form :inline="true" :model="filters" @submit.prevent="searchVideos">
        <el-form-item label="搜索标题">
          <el-input
            v-model="filters.Search"
            placeholder="输入关键词..."
            clearable
            style="width: 220px"
            @clear="searchVideos"
            @keyup.enter="searchVideos"
          />
        </el-form-item>
        <el-form-item label="分类">
          <el-select v-model="filters.CategoryId" placeholder="全部分类" clearable style="width: 140px">
            <el-option v-for="c in categories" :key="c.Id" :label="c.Name" :value="c.Id" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="filters.Status" placeholder="全部状态" clearable style="width: 120px">
            <el-option label="等待中" value="Pending" />
            <el-option label="转码中" value="Transcoding" />
            <el-option label="已就绪" value="Ready" />
            <el-option label="失败" value="Failed" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="searchVideos">搜索</el-button>
          <el-button @click="resetFilters">重置</el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- 视频列表表格 -->
    <el-card class="table-card" shadow="never">
      <el-table
        :data="videos"
        v-loading="loading"
        stripe
        border
        style="width: 100%"
        @sort-change="handleSortChange"
        :default-sort="{ prop: 'CreatedAt', order: 'descending' }"
      >
        <el-table-column label="缩略图" width="120" align="center">
          <template #default="{ row }">
            <el-image
              v-if="row.ThumbnailUrl"
              :src="row.ThumbnailUrl"
              fit="cover"
              style="width: 96px; height: 54px; border-radius: 4px"
              :preview-src-list="[row.ThumbnailUrl]"
              preview-teleported
              hide-on-click-modal
            >
              <template #error>
                <div class="thumb-placeholder">
                  <el-icon :size="24"><VideoPlay /></el-icon>
                </div>
              </template>
            </el-image>
            <div v-else class="thumb-placeholder">
              <el-icon :size="24"><VideoPlay /></el-icon>
            </div>
          </template>
        </el-table-column>

        <el-table-column prop="Title" label="标题" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <span class="video-title">{{ row.Title }}</span>
          </template>
        </el-table-column>

        <el-table-column prop="UploaderName" label="上传者" width="100" show-overflow-tooltip />

        <el-table-column prop="CategoryName" label="分类" width="100">
          <template #default="{ row }">
            <el-tag v-if="row.CategoryName" size="small" type="info">{{ row.CategoryName }}</el-tag>
            <span v-else class="text-muted">未分类</span>
          </template>
        </el-table-column>

        <el-table-column prop="Status" label="状态" width="90" align="center">
          <template #default="{ row }">
            <el-tag :type="getStatusColor(row.Status)" size="small" effect="light">
              {{ getStatusLabel(row.Status) }}
            </el-tag>
          </template>
        </el-table-column>

        <el-table-column prop="FileSize" label="大小" width="100" sortable="custom">
          <template #default="{ row }">
            <span>{{ formatFileSize(row.FileSize) }}</span>
          </template>
        </el-table-column>

        <el-table-column prop="Duration" label="时长" width="80" align="center">
          <template #default="{ row }">
            <span>{{ formatDuration(row.Duration) }}</span>
          </template>
        </el-table-column>

        <el-table-column prop="ViewCount" label="观看" width="80" align="center" sortable="custom">
          <template #default="{ row }">
            <span>{{ row.ViewCount > 0 ? row.ViewCount : '-' }}</span>
          </template>
        </el-table-column>

        <el-table-column prop="CreatedAt" label="创建时间" width="160" sortable="custom">
          <template #default="{ row }">
            <span>{{ formatDate(row.CreatedAt) }}</span>
          </template>
        </el-table-column>

        <el-table-column label="操作" width="240" fixed="right" align="center">
          <template #default="{ row }">
            <el-button size="small" type="primary" @click="openDetail(row)">详情</el-button>
            <el-button size="small" @click="handleDownload(row)">下载</el-button>
            <el-dropdown trigger="click" @command="(cmd: string) => handleStatusChange(row, cmd)" style="margin-left: 4px">
              <el-button size="small">
                状态<el-icon class="el-icon--right"><ArrowDown /></el-icon>
              </el-button>
              <template #dropdown>
                <el-dropdown-menu>
                  <el-dropdown-item command="Pending">设为等待中</el-dropdown-item>
                  <el-dropdown-item command="Failed">设为失败</el-dropdown-item>
                </el-dropdown-menu>
              </template>
            </el-dropdown>
            <el-button size="small" type="danger" @click="handleDelete(row)" style="margin-left: 4px">删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
      <div class="pagination-wrapper">
        <el-pagination
          v-model:current-page="pagination.Page"
          v-model:page-size="pagination.PageSize"
          :total="pagination.Total"
          :page-sizes="[10, 20, 50, 100]"
          layout="total, sizes, prev, pager, next, jumper"
          @current-change="loadVideos"
          @size-change="handleSizeChange"
        />
      </div>
    </el-card>

    <!-- 视频详情弹窗 -->
    <el-dialog
      v-model="detailVisible"
      title="视频详情"
      width="860px"
      destroy-on-close
      top="5vh"
    >
      <div v-loading="detailLoading" class="detail-content">
        <template v-if="currentVideo">
          <!-- 播放器 -->
          <div class="player-wrapper" v-if="currentVideo.PlayUrls?.Master">
            <VideoPlayer :src="currentVideo.PlayUrls.Master" :poster="currentVideo.ThumbnailUrl || undefined" />
          </div>
          <div v-else class="no-playback">
            <el-alert
              :title="getStatusLabel(currentVideo.Status)"
              :type="getStatusAlertType(currentVideo.Status)"
              :description="currentVideo.Status === 'Failed' ? '视频转码失败，可在列表中重置状态重新排队' : currentVideo.Status === 'Transcoding' ? '正在转码中，请稍后再来查看' : '视频等待转码队列处理中'"
              show-icon
              :closable="false"
            />
          </div>

          <!-- 基本信息 -->
          <el-descriptions :column="2" border size="default" style="margin-top: 16px">
            <el-descriptions-item label="视频 ID" :span="2">
              <el-text type="info" style="font-size: 12px; font-family: monospace">{{ currentVideo.Id }}</el-text>
            </el-descriptions-item>
            <el-descriptions-item label="标题">{{ currentVideo.Title }}</el-descriptions-item>
            <el-descriptions-item label="状态">
              <el-tag :type="getStatusColor(currentVideo.Status)" size="small">
                {{ getStatusLabel(currentVideo.Status) }}
              </el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="上传者">
              {{ currentVideo.Uploader.Username }}
              <el-tag v-if="currentVideo.Uploader.Role === 'Admin'" size="small" type="warning" style="margin-left: 4px">管理员</el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="分类">
              {{ currentVideo.CategoryName || '未分类' }}
            </el-descriptions-item>
            <el-descriptions-item label="时长">{{ formatDuration(currentVideo.Duration) }}</el-descriptions-item>
            <el-descriptions-item label="观看次数">{{ currentVideo.ViewCount.toLocaleString() }}</el-descriptions-item>
            <el-descriptions-item label="文件大小">{{ formatFileSize(currentVideo.FileSize) }}</el-descriptions-item>
            <el-descriptions-item label="创建时间">{{ formatDate(currentVideo.CreatedAt) }}</el-descriptions-item>
            <el-descriptions-item label="原始文件名" :span="2">{{ currentVideo.OriginalFileName }}</el-descriptions-item>
          </el-descriptions>

          <!-- 存储路径信息 -->
          <el-collapse style="margin-top: 12px">
            <el-collapse-item title="文件路径信息" name="paths">
              <el-descriptions :column="1" border size="small">
                <el-descriptions-item label="原始文件存储路径">
                  <el-text type="info" style="font-size: 12px; word-break: break-all; font-family: monospace">
                    {{ currentVideo.StoragePath }}
                  </el-text>
                </el-descriptions-item>
                <el-descriptions-item label="HLS 转码输出路径" v-if="currentVideo.HlsBasePath">
                  <el-text type="info" style="font-size: 12px; word-break: break-all; font-family: monospace">
                    {{ currentVideo.HlsBasePath }}
                  </el-text>
                </el-descriptions-item>
              </el-descriptions>
            </el-collapse-item>
            <el-collapse-item title="HLS 播放地址" name="hls" v-if="currentVideo.PlayUrls">
              <el-descriptions :column="1" border size="small">
                <el-descriptions-item label="Master">
                  <el-link type="primary" :underline="false" style="font-size: 12px; word-break: break-all">
                    {{ currentVideo.PlayUrls.Master }}
                  </el-link>
                </el-descriptions-item>
                <el-descriptions-item label="360p" v-if="currentVideo.PlayUrls.Q360p">
                  <el-link type="primary" :underline="false" style="font-size: 12px; word-break: break-all">
                    {{ currentVideo.PlayUrls.Q360p }}
                  </el-link>
                </el-descriptions-item>
                <el-descriptions-item label="720p" v-if="currentVideo.PlayUrls.Q720p">
                  <el-link type="primary" :underline="false" style="font-size: 12px; word-break: break-all">
                    {{ currentVideo.PlayUrls.Q720p }}
                  </el-link>
                </el-descriptions-item>
                <el-descriptions-item label="1080p" v-if="currentVideo.PlayUrls.Q1080p">
                  <el-link type="primary" :underline="false" style="font-size: 12px; word-break: break-all">
                    {{ currentVideo.PlayUrls.Q1080p }}
                  </el-link>
                </el-descriptions-item>
              </el-descriptions>
            </el-collapse-item>
          </el-collapse>

          <!-- 转码任务状态 -->
          <div v-if="currentVideo.TranscodeTasks && currentVideo.TranscodeTasks.length > 0" class="transcode-section">
            <h4 style="margin: 0 0 8px">转码进度</h4>
            <div v-for="task in currentVideo.TranscodeTasks" :key="task.Quality" class="task-row">
              <span class="task-quality">
                <el-tag size="small" :type="task.Status === 'Done' ? 'success' : task.Status === 'Failed' ? 'danger' : 'info'">
                  {{ task.Quality }}
                </el-tag>
              </span>
              <el-progress
                :percentage="task.Progress"
                :status="task.Status === 'Done' ? 'success' : task.Status === 'Failed' ? 'exception' : undefined"
                :stroke-width="14"
                style="flex: 1; margin: 0 12px"
              />
              <span class="task-status">{{ getStatusLabel(task.Status) }}</span>
              <el-tooltip v-if="task.ErrorMessage" :content="task.ErrorMessage" placement="top">
                <el-icon class="error-icon"><WarningFilled /></el-icon>
              </el-tooltip>
            </div>
          </div>

          <!-- 视频描述 -->
          <div v-if="currentVideo.Description" class="description-section">
            <h4 style="margin: 0 0 8px">视频描述</h4>
            <p class="video-description">{{ currentVideo.Description }}</p>
          </div>
        </template>
      </div>

      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
        <el-button
          v-if="currentVideo?.OriginalFileName"
          type="primary"
          @click="handleDownload(currentVideo!)"
        >
          下载原文件 ({{ formatFileSize(currentVideo?.FileSize || 0) }})
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { getVideos, getVideo, deleteVideo, changeVideoStatus, downloadVideo } from '@/api/videos'
import { getCategories } from '@/api/categories'
import { StatusLabel, StatusColor } from '@/types/enums'
import type { VideoListItem, VideoDetail, VideoQueryParams, CategoryDto } from '@/types/api'
import VideoPlayer from '@/components/common/VideoPlayer.vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { VideoPlay, ArrowDown, WarningFilled } from '@element-plus/icons-vue'

const loading = ref(false)
const videos = ref<VideoListItem[]>([])
const categories = ref<CategoryDto[]>([])

const filters = reactive<VideoQueryParams>({
  Search: '',
  CategoryId: undefined,
  Status: undefined,
  Page: 1,
  PageSize: 20,
  SortBy: 'Date',
  SortOrder: 'Desc'
})

const pagination = reactive({
  Page: 1,
  PageSize: 20,
  Total: 0
})

// 详情弹窗
const detailVisible = ref(false)
const detailLoading = ref(false)
const currentVideo = ref<VideoDetail | null>(null)

async function loadCategories() {
  try {
    const res = await getCategories()
    categories.value = res.data
  } catch { /* ignore */ }
}

async function loadVideos() {
  loading.value = true
  try {
    filters.Page = pagination.Page
    filters.PageSize = pagination.PageSize
    const res = await getVideos(filters)
    videos.value = res.data.Items
    pagination.Total = res.data.Total
    pagination.Page = res.data.Page
    pagination.PageSize = res.data.PageSize
  } catch (e: any) {
    ElMessage.error('加载视频列表失败: ' + (e.response?.data?.message || e.message || '未知错误'))
  } finally {
    loading.value = false
  }
}

function searchVideos() {
  pagination.Page = 1
  loadVideos()
}

function resetFilters() {
  filters.Search = ''
  filters.CategoryId = undefined
  filters.Status = undefined
  filters.SortBy = 'Date'
  filters.SortOrder = 'Desc'
  pagination.Page = 1
  loadVideos()
}

function handleSizeChange(size: number) {
  pagination.PageSize = size
  pagination.Page = 1
  loadVideos()
}

function handleSortChange({ prop, order }: { prop: string; order: string | null }) {
  if (!order) {
    filters.SortBy = 'Date'
    filters.SortOrder = 'Desc'
  } else {
    const sortMap: Record<string, string> = { CreatedAt: 'Date', ViewCount: 'Views', FileSize: 'Date', Title: 'Title' }
    filters.SortBy = sortMap[prop] || 'Date'
    filters.SortOrder = order === 'ascending' ? 'Asc' : 'Desc'
  }
  loadVideos()
}

async function openDetail(row: VideoListItem) {
  detailVisible.value = true
  detailLoading.value = true
  currentVideo.value = null
  try {
    const res = await getVideo(row.Id)
    currentVideo.value = res.data
  } catch (e: any) {
    ElMessage.error('加载视频详情失败')
    detailVisible.value = false
  } finally {
    detailLoading.value = false
  }
}

async function handleStatusChange(row: VideoListItem, targetStatus: string) {
  try {
    await ElMessageBox.confirm(
      `确定将视频「${row.Title}」的状态改为「${StatusLabel[targetStatus] || targetStatus}」？`,
      '状态变更确认',
      { confirmButtonText: '确定', cancelButtonText: '取消', type: 'warning' }
    )
    await changeVideoStatus(row.Id, { Status: targetStatus })
    ElMessage.success('状态变更成功')
    loadVideos()
  } catch (e: any) {
    if (e !== 'cancel') {
      ElMessage.error('状态变更失败: ' + (e.response?.data?.message || e.message))
    }
  }
}

async function handleDownload(row: VideoListItem | VideoDetail) {
  try {
    ElMessage.info('正在准备下载...')
    await downloadVideo(row.Id, row.OriginalFileName || `video_${row.Id}.mp4`)
    ElMessage.success('下载已开始')
  } catch (e: any) {
    ElMessage.error('下载失败: ' + (e.response?.data?.message || e.message))
  }
}

async function handleDelete(row: VideoListItem) {
  try {
    await ElMessageBox.confirm(
      `确定删除视频「${row.Title}」？此操作不可撤销！`,
      '删除确认',
      { confirmButtonText: '确定删除', cancelButtonText: '取消', type: 'warning' }
    )
    await deleteVideo(row.Id)
    ElMessage.success('删除成功')
    loadVideos()
  } catch (e: any) {
    if (e !== 'cancel') {
      ElMessage.error('删除失败: ' + (e.response?.data?.message || e.message))
    }
  }
}

// 工具函数
function getStatusLabel(status: string) {
  return StatusLabel[status] || status
}

function getStatusColor(status: string) {
  return (StatusColor[status] as any) || 'info'
}

function getStatusAlertType(status: string): 'success' | 'warning' | 'error' | 'info' {
  if (status === 'Ready') return 'success'
  if (status === 'Failed') return 'error'
  if (status === 'Transcoding') return 'warning'
  return 'info'
}

function formatFileSize(bytes: number): string {
  if (!bytes || bytes <= 0) return '0 B'
  const units = ['B', 'KB', 'MB', 'GB', 'TB']
  const i = Math.floor(Math.log(bytes) / Math.log(1024))
  return (bytes / Math.pow(1024, i)).toFixed(i >= 2 ? 2 : 0) + ' ' + units[i]
}

function formatDuration(seconds: number | null): string {
  if (!seconds) return '-'
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  const s = seconds % 60
  return h > 0
    ? `${h}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`
    : `${m}:${String(s).padStart(2, '0')}`
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleString('zh-CN', {
    year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit'
  })
}

onMounted(() => {
  loadCategories()
  loadVideos()
})
</script>

<style scoped>
.admin-videos {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  animation: fadeIn 0.3s ease;
}

.filter-card {
  margin-bottom: 0;
  border-radius: var(--radius-md);
}
.filter-card :deep(.el-card__body) {
  padding-bottom: 2px;
}

.table-card {
  border-radius: var(--radius-md);
}

.table-card :deep(.el-card__body) {
  padding: var(--space-md);
}

.thumb-placeholder {
  width: 96px;
  height: 54px;
  background: var(--color-surface);
  border-radius: var(--radius-sm);
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--color-text-tertiary);
}

.video-title {
  font-weight: 500;
  color: var(--color-text-primary);
}

.text-muted {
  color: var(--color-text-tertiary);
  font-size: 13px;
}

.pagination-wrapper {
  display: flex;
  justify-content: flex-end;
  margin-top: var(--space-md);
}

.player-wrapper {
  aspect-ratio: 16 / 9;
  background: #000;
  border-radius: var(--radius-sm);
  overflow: hidden;
}

.player-wrapper :deep(video) {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.no-playback {
  margin-bottom: var(--space-md);
}

.transcode-section {
  margin-top: var(--space-md);
  padding: var(--space-md);
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
}

.task-row {
  display: flex;
  align-items: center;
  margin-bottom: var(--space-xs);
}

.task-row:last-child {
  margin-bottom: 0;
}

.task-quality {
  width: 56px;
  flex-shrink: 0;
}

.task-status {
  font-size: 13px;
  color: var(--color-text-secondary);
  width: 50px;
  flex-shrink: 0;
  text-align: right;
}

.error-icon {
  color: var(--color-danger);
  margin-left: var(--space-xs);
  cursor: pointer;
  flex-shrink: 0;
}

.description-section {
  margin-top: var(--space-md);
}

.video-description {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 1.6;
  margin: 0;
  white-space: pre-wrap;
}
</style>
