<template>
  <div class="settings-page">
    <div class="page-header">
      <h2 class="page-title">转码引擎配置</h2>
      <p class="page-desc">调整视频转码参数，修改后对后续新提交的转码任务生效</p>
    </div>

    <div v-loading="loading" class="settings-body">
      <!-- GPU/CPU Mode -->
      <el-card shadow="never" class="setting-card">
        <template #header>
          <div class="card-title">硬件加速模式</div>
        </template>
        <el-radio-group v-model="form.GpuMode" class="mode-group">
          <el-radio value="auto" class="mode-option">
            <div class="mode-content">
              <span class="mode-name">自动检测</span>
              <span class="mode-desc">启动时检测 NVENC 可用性，自动选择 GPU/CPU 编码</span>
            </div>
          </el-radio>
          <el-radio value="force-gpu" class="mode-option">
            <div class="mode-content">
              <span class="mode-name">强制 GPU (NVENC)</span>
              <span class="mode-desc">强制使用 NVIDIA NVENC 硬件加速编码，需重启生效</span>
            </div>
          </el-radio>
          <el-radio value="force-cpu" class="mode-option">
            <div class="mode-content">
              <span class="mode-name">强制 CPU (libx264)</span>
              <span class="mode-desc">强制使用纯 CPU 软件编码，需重启生效</span>
            </div>
          </el-radio>
        </el-radio-group>
      </el-card>

      <!-- Encryption -->
      <el-card shadow="never" class="setting-card">
        <template #header>
          <div class="card-title">HLS 安全加密</div>
        </template>
        <div class="encryption-row">
          <div class="encryption-info">
            <span class="encryption-name">AES-128 加密</span>
            <span class="encryption-desc">启用后新转码的视频分片将自动加密，hls.js 播放器自动解密</span>
          </div>
          <el-switch v-model="form.EnableEncryption" />
        </div>
      </el-card>

      <!-- Concurrency -->
      <el-card shadow="never" class="setting-card">
        <template #header>
          <div class="card-title">
            并发数
            <el-tag size="small" type="info" effect="plain">需重启后台服务生效</el-tag>
          </div>
        </template>
        <div class="concurrency-grid">
          <div class="concurrency-item">
            <label class="slider-label">
              <span>GPU 最大并发</span>
              <strong>{{ form.GpuConcurrency }}</strong>
            </label>
            <el-slider
              v-model="form.GpuConcurrency"
              :min="1"
              :max="8"
              :step="1"
              show-stops
              :marks="{ 1: '1', 4: '4', 8: '8' }"
            />
          </div>
          <div class="concurrency-item">
            <label class="slider-label">
              <span>CPU 最大并发</span>
              <strong>{{ form.CpuConcurrency }}</strong>
            </label>
            <el-slider
              v-model="form.CpuConcurrency"
              :min="1"
              :max="6"
              :step="1"
              show-stops
              :marks="{ 1: '1', 2: '2', 4: '4', 6: '6' }"
            />
          </div>
        </div>
      </el-card>

      <!-- Quality Presets -->
      <el-card shadow="never" class="setting-card">
        <template #header>
          <div class="card-title">画质预设</div>
        </template>
        <div class="quality-table">
          <div class="quality-header">
            <span class="col-toggle">启用</span>
            <span class="col-quality">画质</span>
            <span class="col-res">分辨率</span>
            <span class="col-vbitrate">视频码率 (kbps)</span>
            <span class="col-abitrate">音频码率 (kbps)</span>
            <span class="col-cq">GPU CQ</span>
            <span class="col-crf">CPU CRF</span>
          </div>
          <div
            v-for="(q, idx) in form.Qualities"
            :key="q.Quality"
            class="quality-row"
            :class="{ 'quality-row--disabled': !q.Enabled }"
          >
            <div class="col-toggle">
              <el-switch v-model="q.Enabled" size="small" @change="onQualityToggle(idx)" />
            </div>
            <div class="col-quality">
              <el-tag
                :type="q.Enabled ? 'primary' : 'info'"
                size="small"
                effect="plain"
              >{{ q.Quality }}</el-tag>
            </div>
            <div class="col-res">
              <span class="res-label">{{ q.Width }}×{{ q.Height }}</span>
            </div>
            <div class="col-vbitrate">
              <el-input-number
                v-model="q.VideoBitrate"
                :min="100"
                :max="20000"
                :step="100"
                :disabled="!q.Enabled"
                size="small"
                controls-position="right"
              />
            </div>
            <div class="col-abitrate">
              <el-select
                v-model="q.AudioBitrate"
                :disabled="!q.Enabled"
                size="small"
              >
                <el-option :value="96" label="96k" />
                <el-option :value="128" label="128k" />
                <el-option :value="192" label="192k" />
                <el-option :value="256" label="256k" />
                <el-option :value="320" label="320k" />
              </el-select>
            </div>
            <div class="col-cq">
              <el-input-number
                v-model="q.GpuCq"
                :min="16"
                :max="40"
                :step="1"
                :disabled="!q.Enabled"
                size="small"
                controls-position="right"
              />
            </div>
            <div class="col-crf">
              <el-input-number
                v-model="q.CpuCrf"
                :min="16"
                :max="40"
                :step="1"
                :disabled="!q.Enabled"
                size="small"
                controls-position="right"
              />
            </div>
          </div>
        </div>
        <div class="quality-info">
          <el-text type="info" size="small">
            <strong>GPU CQ</strong> (Constant Quality): 值越低质量越高 · 
            <strong>CPU CRF</strong> (Constant Rate Factor): 值越低质量越高
            · 推荐范围 18–32
          </el-text>
        </div>
      </el-card>

      <!-- Actions -->
      <div class="form-actions">
        <el-button
          type="primary"
          size="large"
          :loading="saving"
          @click="handleSave"
          class="btn-save"
        >
          <el-icon><Check /></el-icon> 保存配置
        </el-button>
        <el-button size="large" :loading="resetting" @click="handleReset">
          恢复默认值
        </el-button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Check } from '@element-plus/icons-vue'
import { getSettings, updateSettings, resetTranscodeSettings } from '@/api/admin'
import type { TranscodeEngineSettings, TranscodeQualitySetting } from '@/types/api'

const loading = ref(true)
const saving = ref(false)
const resetting = ref(false)

const form = reactive<TranscodeEngineSettings>({
  Qualities: [],
  GpuMode: 'auto',
  GpuConcurrency: 4,
  CpuConcurrency: 2,
  FfmpegPath: 'C:\\ffmpeg\\bin\\ffmpeg.exe',
  EnableEncryption: false
})

async function loadSettings() {
  loading.value = true
  try {
    const res = await getSettings()
    const engine = res.data.TranscodeEngine
    form.GpuMode = engine.GpuMode
    form.GpuConcurrency = engine.GpuConcurrency
    form.CpuConcurrency = engine.CpuConcurrency
    form.FfmpegPath = engine.FfmpegPath
    form.EnableEncryption = engine.EnableEncryption || false
    form.Qualities = engine.Qualities.map(q => ({ ...q }))
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '加载设置失败')
  } finally {
    loading.value = false
  }
}

function onQualityToggle(idx: number) {
  // Pass: the v-model already toggled the value
}

async function handleSave() {
  saving.value = true
  try {
    await updateSettings({ TranscodeEngine: { ...form } })
    ElMessage.success('设置已保存')
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '保存失败')
  } finally {
    saving.value = false
  }
}

async function handleReset() {
  try {
    await ElMessageBox.confirm(
      '确定恢复转码配置到出厂默认值？',
      '恢复默认',
      { confirmButtonText: '确定', cancelButtonText: '取消', type: 'warning' }
    )
    resetting.value = true
    const res = await resetTranscodeSettings()
    const engine = res.data.TranscodeEngine
    form.GpuMode = engine.GpuMode
    form.GpuConcurrency = engine.GpuConcurrency
    form.CpuConcurrency = engine.CpuConcurrency
    form.FfmpegPath = engine.FfmpegPath
    form.EnableEncryption = engine.EnableEncryption || false
    form.Qualities = engine.Qualities.map(q => ({ ...q }))
    ElMessage.success('已恢复默认设置')
  } catch (e) {
    if (e !== 'cancel') ElMessage.error('重置失败')
  } finally {
    resetting.value = false
  }
}

onMounted(() => {
  loadSettings()
})
</script>

<style scoped>
.settings-page {
  animation: fadeIn 0.3s ease;
  max-width: 840px;
}

.page-header {
  margin-bottom: var(--space-xl);
}

.page-title {
  font-family: var(--font-display);
  font-size: 22px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-xs);
  letter-spacing: -0.3px;
}

.page-desc {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

.settings-body {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
}

/* ===== Cards ===== */
.setting-card {
  border-radius: var(--radius-md);
}

.setting-card :deep(.el-card__header) {
  padding: 14px 20px;
  border-bottom-color: var(--color-border);
}

.card-title {
  font-weight: 600;
  font-size: 14px;
  color: var(--color-text-primary);
  display: flex;
  align-items: center;
  gap: var(--space-sm);
}

/* ===== GPU Mode ===== */
.mode-group {
  display: flex;
  flex-direction: column;
  gap: 12px;
  width: 100%;
}

.mode-option {
  display: flex !important;
  align-items: flex-start;
  width: 100%;
  margin-right: 0 !important;
  padding: 12px 16px;
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
  transition: all var(--transition-fast);
}

.mode-option.is-checked {
  border-color: var(--color-accent);
  background: var(--color-accent-soft);
}

/* Encryption */
.encryption-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-lg);
}

.encryption-info {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.encryption-name {
  font-weight: 600;
  font-size: 14px;
  color: var(--color-text-primary);
}

.encryption-desc {
  font-size: 12px;
  color: var(--color-text-tertiary);
}

.mode-content {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.mode-name {
  font-weight: 600;
  font-size: 14px;
  color: var(--color-text-primary);
}

.mode-desc {
  font-size: 12px;
  color: var(--color-text-tertiary);
}

/* ===== Concurrency ===== */
.concurrency-grid {
  display: flex;
  flex-direction: column;
  gap: var(--space-xl);
}

.concurrency-item {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.slider-label {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 13px;
  color: var(--color-text-secondary);
}

.slider-label strong {
  font-family: var(--font-mono);
  font-size: 18px;
  color: var(--color-text-primary);
}

/* ===== Quality Table ===== */
.quality-table {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.quality-header {
  display: grid;
  grid-template-columns: 56px 80px 90px 1fr 110px 80px 80px;
  gap: 12px;
  align-items: center;
  padding: 8px 4px;
  font-size: 11px;
  font-weight: 600;
  color: var(--color-text-tertiary);
  text-transform: uppercase;
  letter-spacing: 0.3px;
  border-bottom: 1px solid var(--color-border);
}

.quality-row {
  display: grid;
  grid-template-columns: 56px 80px 90px 1fr 110px 80px 80px;
  gap: 12px;
  align-items: center;
  padding: 8px 4px;
  border-radius: var(--radius-sm);
  transition: background var(--transition-fast);
}

.quality-row:hover {
  background: var(--color-surface);
}

.quality-row--disabled {
  opacity: 0.5;
}

.col-toggle {
  display: flex;
  justify-content: center;
}

.col-quality {
  display: flex;
  align-items: center;
}

.col-res .res-label {
  font-family: var(--font-mono);
  font-size: 12px;
  color: var(--color-text-secondary);
}

.col-vbitrate :deep(.el-input-number),
.col-cq :deep(.el-input-number),
.col-crf :deep(.el-input-number) {
  width: 100%;
  min-width: 100px;
}

.col-abitrate {
  min-width: 100px;
}

.col-abitrate .el-select {
  width: 100%;
}

.quality-info {
  margin-top: var(--space-md);
  padding-top: var(--space-md);
  border-top: 1px solid var(--color-border);
}

/* ===== Actions ===== */
.form-actions {
  display: flex;
  gap: var(--space-md);
  justify-content: flex-start;
  padding: var(--space-md) 0;
}

.btn-save {
  min-width: 160px;
}
</style>
