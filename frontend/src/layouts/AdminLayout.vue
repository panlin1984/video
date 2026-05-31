<template>
  <div class="admin-layout">
    <!-- Sidebar -->
    <aside class="admin-sidebar">
      <div class="sidebar-header">
        <router-link to="/" class="sidebar-logo">
          <span class="logo-icon">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
              <polygon points="23 7 16 12 23 17 23 7" />
              <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
            </svg>
          </span>
          <span class="logo-text">VideoHub</span>
        </router-link>
        <div class="sidebar-badge">管理</div>
      </div>

      <el-menu
        :default-active="activeMenu"
        router
        class="sidebar-menu"
      >
        <el-menu-item index="/admin">
          <el-icon><DataAnalysis /></el-icon>
          <span>仪表盘</span>
        </el-menu-item>
        <el-menu-item index="/admin/videos">
          <el-icon><VideoPlay /></el-icon>
          <span>视频管理</span>
        </el-menu-item>
        <el-menu-item index="/admin/categories">
          <el-icon><Collection /></el-icon>
          <span>分类管理</span>
        </el-menu-item>
        <el-menu-item index="/admin/storage">
          <el-icon><FolderOpened /></el-icon>
          <span>存储管理</span>
        </el-menu-item>
        <el-menu-item index="/admin/transcode">
          <el-icon><Monitor /></el-icon>
          <span>转码监控</span>
        </el-menu-item>
        <el-menu-item index="/admin/users">
          <el-icon><User /></el-icon>
          <span>用户管理</span>
        </el-menu-item>
        <el-menu-item index="/admin/apikeys">
          <el-icon><Key /></el-icon>
          <span>API 密钥</span>
        </el-menu-item>
      </el-menu>

      <div class="sidebar-footer">
        <el-button class="sidebar-footer-btn" text @click="$router.push('/admin/settings')">
          <el-icon><Setting /></el-icon>
          <span>系统设置</span>
        </el-button>
      </div>
    </aside>

    <!-- Main -->
    <div class="admin-main-area">
      <!-- Top bar -->
      <header class="admin-topbar">
        <div class="topbar-left">
          <h2 class="page-title">{{ pageTitle }}</h2>
        </div>
        <div class="topbar-right">
          <el-button class="topbar-btn" link @click="$router.push('/admin/upload')">
            <el-icon><Upload /></el-icon>
            <span>上传视频</span>
          </el-button>
          <div class="topbar-sep" />
          <el-dropdown trigger="click" @command="handleCommand">
            <div class="admin-avatar">
              <span>{{ authStore.username?.charAt(0).toUpperCase() }}</span>
            </div>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item command="home">
                  <el-icon><HomeFilled /></el-icon> 返回首页
                </el-dropdown-item>
                <el-dropdown-item divided command="logout">
                  <el-icon><SwitchButton /></el-icon> 退出登录
                </el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </header>

      <!-- Content -->
      <main class="admin-content">
        <router-view />
      </main>
    </div>

    <!-- Theme Switcher -->
    <ThemeSwitcher />
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import {
  DataAnalysis, VideoPlay, Collection, FolderOpened,
  Monitor, Upload, SwitchButton, Setting, User, Key
} from '@element-plus/icons-vue'
import ThemeSwitcher from '@/components/common/ThemeSwitcher.vue'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()

const activeMenu = computed(() => route.path)

const pageTitle = computed(() => {
  const map: Record<string, string> = {
    '/admin': '仪表盘',
    '/admin/upload': '上传视频',
    '/admin/videos': '视频管理',
    '/admin/categories': '分类管理',
    '/admin/storage': '存储管理',
    '/admin/transcode': '转码监控',
    '/admin/settings': '系统设置',
    '/admin/users': '用户管理'
  }
  return map[route.path] || '管理后台'
})

function handleCommand(cmd: string) {
  if (cmd === 'logout') {
    authStore.logout()
    router.push('/login')
  } else if (cmd === 'home') {
    router.push('/')
  }
}
</script>

<style scoped>
.admin-layout {
  display: flex;
  height: 100vh;
  background: var(--color-bg-primary);
}

/* ===== Sidebar ===== */
.admin-sidebar {
  width: var(--sidebar-width);
  flex-shrink: 0;
  background: var(--color-bg-secondary);
  border-right: 1px solid var(--color-border);
  display: flex;
  flex-direction: column;
  position: sticky;
  top: 0;
  height: 100vh;
}

.sidebar-header {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  padding: var(--space-lg) var(--space-md);
  border-bottom: 1px solid var(--color-border);
}

.sidebar-logo {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  text-decoration: none;
  color: var(--color-text-primary);
  flex: 1;
}

.logo-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  background: var(--color-accent);
  border-radius: var(--radius-sm);
  color: white;
}

.logo-text {
  font-family: var(--font-display);
  font-size: 18px;
  font-weight: 700;
  letter-spacing: -0.3px;
  color: var(--color-text-primary);
}

.sidebar-badge {
  font-size: 10px;
  padding: 2px 8px;
  border-radius: var(--radius-full);
  background: var(--color-accent-soft);
  color: var(--color-accent);
  font-weight: 600;
  letter-spacing: 0.5px;
  text-transform: uppercase;
}

/* Menu */
.sidebar-menu {
  flex: 1;
  padding: var(--space-sm);
  background: transparent !important;
  border: none !important;
}

.sidebar-menu .el-menu-item {
  border-radius: var(--radius-sm);
  margin-bottom: 2px;
  height: 42px;
  line-height: 42px;
  font-size: 13px;
  color: var(--color-text-secondary);
}

.sidebar-menu .el-menu-item:hover {
  color: var(--color-text-primary);
}

.sidebar-menu .el-menu-item.is-active {
  color: var(--color-accent) !important;
  background: var(--color-accent-soft) !important;
  font-weight: 600;
}

.sidebar-menu .el-menu-item .el-icon {
  font-size: 18px;
}

/* Footer */
.sidebar-footer {
  padding: var(--space-md);
  border-top: 1px solid var(--color-border);
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.sidebar-footer-btn,
.btn-back {
  width: 100%;
  justify-content: flex-start;
  color: var(--color-text-tertiary);
  font-size: 13px;
  transition: color var(--transition-fast);
}

.sidebar-footer-btn:hover,
.btn-back:hover {
  color: var(--color-text-primary);
}

/* ===== Main Area ===== */
.admin-main-area {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

/* Top Bar */
.admin-topbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 var(--space-xl);
  height: 60px;
  background: rgba(12, 12, 20, 0.6);
  backdrop-filter: blur(20px);
  border-bottom: 1px solid var(--color-border);
  flex-shrink: 0;
}

.page-title {
  font-family: var(--font-display);
  font-size: 18px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0;
  letter-spacing: -0.3px;
}

.topbar-right {
  display: flex;
  align-items: center;
  gap: var(--space-md);
}

.topbar-btn {
  color: var(--color-accent) !important;
  font-size: 13px;
  font-weight: 500;
  transition: opacity var(--transition-fast), color var(--transition-fast);
}

.topbar-btn:hover {
  color: var(--color-accent-hover) !important;
  opacity: 1;
}

.topbar-sep {
  width: 1px;
  height: 20px;
  background: var(--color-border);
}

.admin-avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background: var(--color-accent);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all var(--transition-fast);
  color: white;
  font-weight: 600;
  font-size: 13px;
  font-family: var(--font-display);
}

.admin-avatar:hover {
  transform: scale(1.08);
  box-shadow: var(--shadow-glow-sm);
}

/* Content */
.admin-content {
  flex: 1;
  overflow-y: auto;
  padding: var(--space-xl);
}
</style>
