<template>
  <div class="layout-default">
    <!-- Ambient background gradient -->
    <div class="ambient-bg" aria-hidden="true">
      <div class="ambient-orbe ambient-orbe--1" />
      <div class="ambient-orbe ambient-orbe--2" />
    </div>

    <!-- Header -->
    <header class="app-header">
      <div class="header-inner">
        <div class="header-left">
          <router-link to="/" class="logo-link">
            <span class="logo-icon">
              <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <polygon points="23 7 16 12 23 17 23 7" />
                <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
              </svg>
            </span>
            <span class="logo-text">Video<span class="logo-accent">Hub</span></span>
          </router-link>
        </div>

        <div class="header-center">
          <div class="search-wrapper">
            <el-input
              v-model="searchQuery"
              placeholder="搜索视频..."
              class="search-input"
              clearable
              @keyup.enter="onSearch"
              @clear="onClear"
            >
              <template #prefix>
                <el-icon class="search-icon"><Search /></el-icon>
              </template>
            </el-input>
          </div>
        </div>

        <div class="header-right">
          <template v-if="authStore.isLoggedIn">
            <el-button class="btn-upload" type="primary" @click="$router.push('/upload')">
              <el-icon><Upload /></el-icon>
              <span>上传</span>
            </el-button>
            <el-dropdown @command="handleUserCommand" trigger="click">
              <div class="user-avatar">
                <span class="avatar-text">{{ authStore.username?.charAt(0).toUpperCase() }}</span>
              </div>
              <template #dropdown>
                <el-dropdown-menu>
                  <div class="dropdown-user-info">
                    <span class="dropdown-username">{{ authStore.username }}</span>
                    <span v-if="authStore.isAdmin" class="dropdown-badge">管理员</span>
                  </div>
                  <el-dropdown-item divided command="admin" v-if="authStore.isAdmin">
                    <el-icon><Setting /></el-icon> 管理后台
                  </el-dropdown-item>
                  <el-dropdown-item command="logout">
                    <el-icon><SwitchButton /></el-icon> 退出登录
                  </el-dropdown-item>
                </el-dropdown-menu>
              </template>
            </el-dropdown>
        </template>
        <template v-else>
          <div class="header-actions">
            <el-button class="btn-login" type="primary" @click="$router.push('/login')">登录</el-button>
          </div>
        </template>
        </div>
      </div>
    </header>

    <!-- Main Content -->
    <main class="app-main">
      <router-view v-slot="{ Component, route: r }">
        <transition
          :name="'page-' + (r.meta.transition || 'fade')"
          mode="out-in"
          appear
        >
          <component :is="Component" :key="r.path" />
        </transition>
      </router-view>
    </main>

    <!-- Footer -->
    <footer class="app-footer">
      <div class="footer-inner">
        <div class="footer-left">
          <span class="footer-logo">VideoHub</span>
          <span class="footer-sep">·</span>
          <span class="footer-text">视频分发与转码平台</span>
        </div>
        <div class="footer-right">
          <span class="footer-text">&copy; 2026 VideoHub</span>
        </div>
      </div>
    </footer>

    <!-- Theme Switcher -->
    <ThemeSwitcher />
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { Search, Upload, Setting, SwitchButton } from '@element-plus/icons-vue'
import ThemeSwitcher from '@/components/common/ThemeSwitcher.vue'

const authStore = useAuthStore()
const router = useRouter()
const searchQuery = ref('')

function onSearch() {
  if (searchQuery.value.trim()) {
    router.push({ name: 'Home', query: { search: searchQuery.value.trim() } })
  }
}

function onClear() {
  router.push({ name: 'Home', query: {} })
}

function handleUserCommand(command: string) {
  if (command === 'logout') {
    authStore.logout()
    router.push('/login')
  } else if (command === 'admin') {
    router.push('/admin')
  }
}
</script>

<style scoped>
/* ===== Layout ===== */
.layout-default {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  position: relative;
}

/* ===== Ambient Background ===== */
.ambient-bg {
  position: fixed;
  inset: 0;
  pointer-events: none;
  overflow: hidden;
  z-index: 0;
}

.ambient-orbe {
  position: absolute;
  border-radius: 50%;
  filter: blur(80px);
  opacity: 0.15;
}

.ambient-orbe--1 {
  width: 600px;
  height: 600px;
  background: var(--color-accent);
  top: -200px;
  right: -100px;
  animation: float 12s ease-in-out infinite;
}

.ambient-orbe--2 {
  width: 400px;
  height: 400px;
  background: #8b5cf6;
  bottom: -100px;
  left: -80px;
  animation: float 15s ease-in-out infinite reverse;
  opacity: 0.08;
}

/* ===== Header ===== */
.app-header {
  position: sticky;
  top: 0;
  z-index: var(--z-header);
  background: rgba(12, 12, 20, 0.8);
  backdrop-filter: blur(20px) saturate(1.5);
  -webkit-backdrop-filter: blur(20px) saturate(1.5);
  border-bottom: 1px solid var(--color-border);
  height: var(--header-height);
}

.header-inner {
  max-width: var(--max-content-width);
  margin: 0 auto;
  height: 100%;
  display: flex;
  align-items: center;
  padding: 0 var(--space-xl);
  gap: var(--space-lg);
}

.header-left {
  flex-shrink: 0;
}

.logo-link {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  text-decoration: none;
  color: var(--color-text-primary);
  transition: opacity var(--transition-fast);
}

.logo-link:hover {
  opacity: 0.85;
}

.logo-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 34px;
  height: 34px;
  background: var(--color-accent);
  border-radius: var(--radius-sm);
  color: white;
}

.logo-text {
  font-family: var(--font-display);
  font-size: 20px;
  font-weight: 700;
  letter-spacing: -0.3px;
}

.logo-accent {
  color: var(--color-accent);
}

/* Search */
.header-center {
  flex: 1;
  max-width: 480px;
}

.search-wrapper {
  width: 100%;
}

.search-input {
  --el-input-bg-color: rgba(255, 255, 255, 0.05);
  --el-input-border-color: transparent;
  --el-input-hover-border-color: transparent;
  --el-input-focus-border-color: transparent;
}

.search-input :deep(.el-input__wrapper) {
  border-radius: var(--radius-full) !important;
  transition: all var(--transition-base);
  background: rgba(255, 255, 255, 0.05);
}

.search-input :deep(.el-input__wrapper.is-focus) {
  background: rgba(255, 255, 255, 0.08);
  box-shadow: 0 0 0 1px var(--color-accent-soft) inset !important;
}

.search-icon {
  color: var(--color-text-tertiary);
}

/* Right side */
.header-right {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  flex-shrink: 0;
}

.btn-upload {
  border-radius: var(--radius-full);
  padding: 8px 18px;
}

.btn-upload .el-icon {
  margin-right: 2px;
}

.btn-login {
  color: var(--color-text-secondary);
  transition: color var(--transition-fast);
}

.btn-login:hover {
  color: var(--color-text-primary);
}

.btn-register {
  border-radius: var(--radius-full);
}

/* User Avatar */
.user-avatar {
  width: 34px;
  height: 34px;
  border-radius: 50%;
  background: var(--color-accent);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all var(--transition-fast);
  border: 2px solid transparent;
}

.user-avatar:hover {
  transform: scale(1.08);
  border-color: var(--color-accent-hover);
  box-shadow: var(--shadow-glow-sm);
}

.avatar-text {
  color: white;
  font-weight: 600;
  font-size: 14px;
  font-family: var(--font-display);
}

/* Dropdown */
.dropdown-user-info {
  padding: 8px 16px;
  display: flex;
  align-items: center;
  gap: 8px;
}

.dropdown-username {
  font-size: 14px;
  font-weight: 600;
  color: var(--color-text-primary);
}

.dropdown-badge {
  font-size: 11px;
  padding: 1px 8px;
  border-radius: var(--radius-full);
  background: var(--color-warning-soft);
  color: var(--color-warning);
}

/* ===== Main ===== */
.app-main {
  flex: 1;
  padding: var(--space-xl);
  position: relative;
  z-index: 1;
  max-width: var(--max-content-width);
  width: 100%;
  margin: 0 auto;
}

/* ===== Page Transitions ===== */
.page-fade-enter-active,
.page-fade-leave-active {
  transition: opacity 0.2s ease, transform 0.2s ease;
}

.page-fade-enter-from {
  opacity: 0;
  transform: translateY(8px);
}

.page-fade-leave-to {
  opacity: 0;
  transform: translateY(-8px);
}

/* ===== Footer ===== */
.app-footer {
  position: relative;
  z-index: 1;
  border-top: 1px solid var(--color-border);
  background: rgba(12, 12, 20, 0.6);
  backdrop-filter: blur(10px);
}

.footer-inner {
  max-width: var(--max-content-width);
  margin: 0 auto;
  padding: var(--space-lg) var(--space-xl);
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.footer-left {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
}

.footer-logo {
  font-family: var(--font-display);
  font-weight: 700;
  color: var(--color-text-primary);
}

.footer-sep {
  color: var(--color-text-tertiary);
}

.footer-text {
  color: var(--color-text-tertiary);
  font-size: 13px;
}

.footer-right {
  display: flex;
  align-items: center;
}
</style>
