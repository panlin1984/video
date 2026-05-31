<template>
  <div class="auth-page">
    <!-- Ambient background -->
    <div class="auth-bg" aria-hidden="true">
      <div class="bg-orbe bg-orbe--1" />
      <div class="bg-orbe bg-orbe--2" />
      <div class="bg-orbe bg-orbe--3" />
    </div>

    <!-- Decorative grid -->
    <div class="auth-grid" aria-hidden="true" />

    <div class="auth-container">
      <!-- Brand -->
      <div class="auth-brand">
        <router-link to="/" class="brand-link">
          <span class="brand-icon">
            <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <polygon points="23 7 16 12 23 17 23 7" />
              <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
            </svg>
          </span>
          <span class="brand-text">VideoHub</span>
        </router-link>
      </div>

      <!-- Register Card -->
      <div class="auth-card">
        <div class="auth-card-header">
          <h2 class="auth-title">创建账号</h2>
          <p class="auth-subtitle">注册后即可上传和观看视频</p>
        </div>

        <el-form
          ref="formRef"
          :model="form"
          :rules="rules"
          class="auth-form"
          @keyup.enter="handleRegister"
        >
          <el-form-item prop="Username">
            <el-input
              v-model="form.Username"
              placeholder="用户名（3-50个字符）"
              size="large"
            >
              <template #prefix>
                <el-icon><User /></el-icon>
              </template>
            </el-input>
          </el-form-item>

          <el-form-item prop="Email">
            <el-input
              v-model="form.Email"
              placeholder="邮箱地址"
              size="large"
            >
              <template #prefix>
                <el-icon><Message /></el-icon>
              </template>
            </el-input>
          </el-form-item>

          <el-form-item prop="Password">
            <el-input
              v-model="form.Password"
              type="password"
              placeholder="密码（至少6个字符）"
              show-password
              size="large"
            >
              <template #prefix>
                <el-icon><Lock /></el-icon>
              </template>
            </el-input>
          </el-form-item>

          <el-form-item>
            <el-button
              type="primary"
              :loading="loading"
              size="large"
              class="auth-submit"
              @click="handleRegister"
            >
              {{ loading ? '注册中...' : '创建账号' }}
            </el-button>
          </el-form-item>
        </el-form>

        <div class="auth-footer">
          <span>已有账号？</span>
          <router-link to="/login" class="auth-link">立即登录</router-link>
        </div>

        <div class="auth-back">
          <router-link to="/" class="back-link">
            <el-icon><ArrowLeft /></el-icon>
            <span>返回首页</span>
          </router-link>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { User, Lock, Message, ArrowLeft } from '@element-plus/icons-vue'
import type { FormInstance, FormRules } from 'element-plus'
import { ElMessage } from 'element-plus'

const authStore = useAuthStore()
const router = useRouter()
const formRef = ref<FormInstance>()
const loading = ref(false)

const form = reactive({
  Username: '',
  Email: '',
  Password: ''
})

const rules: FormRules = {
  Username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 50, message: '3-50个字符', trigger: 'blur' }
  ],
  Email: [
    { required: true, message: '请输入邮箱', trigger: 'blur' },
    { type: 'email', message: '邮箱格式不正确', trigger: 'blur' }
  ],
  Password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, message: '至少6个字符', trigger: 'blur' }
  ]
}

async function handleRegister() {
  if (!formRef.value) return
  await formRef.value.validate(async (valid) => {
    if (!valid) return
    loading.value = true
    try {
      await authStore.register(form.Username, form.Email, form.Password)
      router.push('/')
    } catch (err: any) {
      ElMessage.error(err.response?.data?.message || '注册失败')
    } finally {
      loading.value = false
    }
  })
}
</script>

<style scoped>
.auth-page {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  position: relative;
  background: var(--color-bg-primary);
  overflow: hidden;
}

.auth-bg {
  position: fixed;
  inset: 0;
  pointer-events: none;
}

.bg-orbe {
  position: absolute;
  border-radius: 50%;
  filter: blur(100px);
}

.bg-orbe--1 {
  width: 500px;
  height: 500px;
  background: var(--color-warning);
  opacity: 0.06;
  top: -150px;
  right: -100px;
  animation: float 14s ease-in-out infinite;
}

.bg-orbe--2 {
  width: 400px;
  height: 400px;
  background: var(--color-accent);
  opacity: 0.08;
  bottom: -100px;
  left: -80px;
  animation: float 18s ease-in-out infinite reverse;
}

.bg-orbe--3 {
  width: 300px;
  height: 300px;
  background: #06b6d4;
  opacity: 0.04;
  top: 50%;
  left: 50%;
  transform: translate(-50%, -50%);
  animation: breathe 8s ease-in-out infinite;
}

.auth-grid {
  position: fixed;
  inset: 0;
  pointer-events: none;
  background-image:
    linear-gradient(rgba(255,255,255,0.02) 1px, transparent 1px),
    linear-gradient(90deg, rgba(255,255,255,0.02) 1px, transparent 1px);
  background-size: 60px 60px;
}

.auth-container {
  position: relative;
  z-index: 1;
  width: 100%;
  max-width: 400px;
  padding: var(--space-xl);
}

.auth-brand {
  text-align: center;
  margin-bottom: var(--space-2xl);
}

.brand-link {
  display: inline-flex;
  align-items: center;
  gap: var(--space-sm);
  text-decoration: none;
  color: var(--color-text-primary);
}

.brand-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 40px;
  height: 40px;
  background: var(--color-accent);
  border-radius: var(--radius-sm);
  color: white;
}

.brand-text {
  font-family: var(--font-display);
  font-size: 24px;
  font-weight: 700;
  letter-spacing: -0.5px;
}

.auth-card {
  background: var(--color-bg-elevated);
  backdrop-filter: blur(20px) saturate(1.4);
  -webkit-backdrop-filter: blur(20px) saturate(1.4);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-lg);
  padding: var(--space-2xl);
  animation: fadeInUp 0.5s ease;
}

.auth-card-header {
  text-align: center;
  margin-bottom: var(--space-xl);
}

.auth-title {
  font-family: var(--font-display);
  font-size: 22px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-xs);
  letter-spacing: -0.3px;
}

.auth-subtitle {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

.auth-form {
  margin-bottom: var(--space-lg);
}

.auth-form :deep(.el-form-item) {
  margin-bottom: var(--space-lg);
}

.auth-form :deep(.el-input__wrapper) {
  border-radius: var(--radius-sm) !important;
  padding: 4px 12px;
}

.auth-form :deep(.el-input__prefix) {
  margin-right: 8px;
}

.auth-form :deep(.el-input__prefix-inner) {
  color: var(--color-text-tertiary);
}

.auth-submit {
  width: 100%;
  border-radius: var(--radius-sm);
  height: 44px;
  font-size: 15px;
  font-weight: 600;
  letter-spacing: 0.3px;
}

.auth-footer {
  text-align: center;
  font-size: 14px;
  color: var(--color-text-tertiary);
}

.auth-link {
  color: var(--color-accent);
  font-weight: 500;
  transition: color var(--transition-fast);
}

.auth-link:hover {
  color: var(--color-accent-hover);
}

.auth-back {
  text-align: center;
  margin-top: var(--space-lg);
  padding-top: var(--space-lg);
  border-top: 1px solid var(--color-border);
}

.back-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: var(--color-text-tertiary);
  font-size: 13px;
  transition: color var(--transition-fast);
}

.back-link:hover {
  color: var(--color-text-secondary);
}
</style>
