<template>
  <div class="apikeys-page">
    <div class="page-header">
      <div>
        <h2 class="page-title">API 密钥管理</h2>
        <p class="page-desc">创建密钥供外部系统调用播放接口，无需登录</p>
      </div>
      <el-button type="primary" @click="openCreateDialog">
        <el-icon><Plus /></el-icon> 创建密钥
      </el-button>
    </div>

    <el-card shadow="never" class="table-card">
      <el-table :data="keys" v-loading="loading" stripe>
        <el-table-column prop="Id" label="ID" width="60" />
        <el-table-column prop="Name" label="名称" min-width="140" />
        <el-table-column label="密钥" min-width="200">
          <template #default="{ row }">
            <div class="key-cell">
              <code class="key-text">{{ row.Key }}</code>
              <el-button size="small" text @click="copyKey(row.Key)">
                <el-icon><CopyDocument /></el-icon>
              </el-button>
            </div>
          </template>
        </el-table-column>
        <el-table-column label="限制视频" width="160">
          <template #default="{ row }">
            <span v-if="row.VideoId" class="video-id-text">{{ row.VideoId.substring(0, 8) }}...</span>
            <el-tag v-else size="small" type="success" effect="plain">全部视频</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="CreatedAt" label="创建时间" width="170">
          <template #default="{ row }">
            {{ formatDate(row.CreatedAt) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="140" align="center">
          <template #default="{ row }">
            <div class="key-example" style="margin-bottom:6px">
              <el-tooltip :content="buildPlayerUrl(row.Key, row.VideoId)" placement="top">
                <el-button size="small" text type="primary" @click="copyKey(buildPlayerUrl(row.Key, row.VideoId))">
                  <el-icon><Link /></el-icon> 复制播放链接
                </el-button>
              </el-tooltip>
            </div>
            <el-button size="small" type="danger" @click="handleDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
      <div v-if="keys.length === 0 && !loading" class="empty-state">
        <el-empty description="暂无 API 密钥" :image-size="80" />
      </div>
    </el-card>

    <!-- info card -->
    <el-card shadow="never" class="info-card" style="margin-top:16px">
      <template #header>
        <span style="font-weight:600">使用方式</span>
      </template>
      <div class="usage-info">
        <p><strong>播放页面：</strong></p>
        <code class="usage-code">{{ playerBaseUrl }}?apikey=YOUR_KEY&video=VIDEO_ID</code>
        <p style="margin-top:12px"><strong>HLS 流地址（直接给 video.js/hls.js）：</strong></p>
        <code class="usage-code">/hls/{videoId}/master.m3u8?apikey=YOUR_KEY</code>
      </div>
    </el-card>

    <!-- Create Dialog -->
    <el-dialog v-model="dialogVisible" title="创建 API 密钥" width="460px" destroy-on-close>
      <el-form ref="formRef" :model="form" label-position="top">
        <el-form-item label="密钥名称" prop="Name" :rules="[{required:true, message:'请输入名称'}]">
          <el-input v-model="form.Name" placeholder="例如：学习平台A" />
        </el-form-item>
        <el-form-item label="限制视频（可选）">
          <el-input v-model="form.VideoId" placeholder="留空 = 允许访问所有视频；填入 GUID 限制单个视频" />
          <span style="font-size:11px;color:var(--color-text-tertiary)">
            填入视频 ID 可限制此密钥只能播放指定视频
          </span>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="handleCreate">创建</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, CopyDocument, Link } from '@element-plus/icons-vue'
import { getApiKeys, createApiKey, deleteApiKey } from '@/api/admin'
import type { ApiKeyItem } from '@/types/api'
import type { FormInstance } from 'element-plus'

const loading = ref(false)
const keys = ref<ApiKeyItem[]>([])

const playerBaseUrl = ref('http://localhost:5173/player.html')

const dialogVisible = ref(false)
const submitting = ref(false)
const formRef = ref<FormInstance>()
const form = reactive({ Name: '', VideoId: '' })

async function loadKeys() {
  loading.value = true
  try {
    const res = await getApiKeys()
    keys.value = res.data
  } catch (err: any) {
    ElMessage.error('加载密钥列表失败')
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  form.Name = ''
  form.VideoId = ''
  dialogVisible.value = true
}

async function handleCreate() {
  if (!formRef.value || !form.Name) return
  submitting.value = true
  try {
    const payload: any = { Name: form.Name }
    if (form.VideoId.trim()) payload.VideoId = form.VideoId.trim()
    await createApiKey(payload)
    ElMessage.success('密钥已创建')
    dialogVisible.value = false
    await loadKeys()
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '创建失败')
  } finally {
    submitting.value = false
  }
}

async function handleDelete(row: ApiKeyItem) {
  try {
    await ElMessageBox.confirm(`确定删除密钥「${row.Name}」？删除后所有使用此密钥的链接将失效。`, '删除确认',
      { confirmButtonText: '确定删除', cancelButtonText: '取消', type: 'warning' })
    await deleteApiKey(row.Id)
    ElMessage.success('已删除')
    await loadKeys()
  } catch (e: any) {
    if (e !== 'cancel') ElMessage.error(e.response?.data?.message || '删除失败')
  }
}

function buildPlayerUrl(key: string, videoId?: string | null): string {
  const vid = videoId || 'VIDEO_ID'
  return `${playerBaseUrl.value}?apikey=${key}&video=${vid}`
}

async function copyKey(text: string) {
  try {
    await navigator.clipboard.writeText(text)
    ElMessage.success('已复制到剪贴板')
  } catch {
    ElMessage.info(text)
  }
}

function formatDate(s: string): string {
  return new Date(s).toLocaleString('zh-CN', {
    year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit'
  })
}

onMounted(() => loadKeys())
</script>

<style scoped>
.apikeys-page { animation: fadeIn 0.3s ease; }
.page-header {
  display: flex; justify-content: space-between; align-items: flex-start;
  margin-bottom: var(--space-xl); gap: var(--space-md);
}
.page-title {
  font-family: var(--font-display); font-size: 22px; font-weight: 700;
  color: var(--color-text-primary); margin: 0 0 var(--space-xs); letter-spacing: -0.3px;
}
.page-desc { color: var(--color-text-tertiary); font-size: 14px; margin: 0; }
.table-card { border-radius: var(--radius-md); }
.table-card :deep(.el-card__body) { padding: var(--space-md); }
.key-cell { display: flex; align-items: center; gap: 4px; }
.key-text {
  font-family: var(--font-mono); font-size: 12px; background: var(--color-surface);
  padding: 3px 8px; border-radius: 4px; color: var(--color-text-secondary);
  max-width: 200px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
}
.video-id-text { font-family: var(--font-mono); font-size: 12px; color: var(--color-text-tertiary); }
.empty-state { padding: var(--space-2xl) 0; }
.usage-info p { margin: 0 0 4px; color: var(--color-text-secondary); font-size: 13px; }
.usage-code {
  display: block; padding: 8px 12px; background: var(--color-surface);
  border-radius: 4px; font-family: var(--font-mono); font-size: 12px;
  color: var(--color-accent); word-break: break-all; margin-top: 4px;
}
.info-card { border-radius: var(--radius-md); }
</style>
