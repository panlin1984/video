<template>
  <div class="theme-switcher" :class="{ 'theme-switcher--open': isOpen }">
    <!-- Toggle button -->
    <button
      class="theme-toggle-btn"
      :title="`切换主题 (当前: ${store.currentThemeInfo.name})`"
      @click="isOpen = !isOpen"
    >
      <span class="toggle-emoji">{{ store.currentThemeInfo.emoji }}</span>
      <svg class="toggle-chevron" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
        <polyline points="6 9 12 15 18 9" />
      </svg>
    </button>

    <!-- Theme panel -->
    <transition name="theme-panel">
      <div v-if="isOpen" class="theme-panel">
        <div class="panel-header">
          <span class="panel-title">切换主题</span>
          <button class="panel-close" @click="isOpen = false">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <line x1="18" y1="6" x2="6" y2="18" />
              <line x1="6" y1="6" x2="18" y2="18" />
            </svg>
          </button>
        </div>
        <div class="theme-list">
          <button
            v-for="theme in store.THEMES"
            :key="theme.id"
            class="theme-item"
            :class="{ 'theme-item--active': store.currentTheme === theme.id }"
            @click="selectTheme(theme.id)"
          >
            <div class="theme-preview" :class="`theme-preview--${theme.id}`">
              <span class="theme-preview-emoji">{{ theme.emoji }}</span>
            </div>
            <div class="theme-info">
              <span class="theme-name">{{ theme.name }}</span>
              <span class="theme-desc">{{ theme.description }}</span>
            </div>
            <div v-if="store.currentTheme === theme.id" class="theme-check">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                <polyline points="20 6 9 17 4 12" />
              </svg>
            </div>
          </button>
        </div>
      </div>
    </transition>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useThemeStore } from '@/stores/theme'

const store = useThemeStore()
const isOpen = ref(false)

function selectTheme(id: string) {
  store.setTheme(id)
  isOpen.value = false
}
</script>

<style scoped>
.theme-switcher {
  position: fixed;
  bottom: 24px;
  right: 24px;
  z-index: 999;
}

/* ===== Toggle Button ===== */
.theme-toggle-btn {
  display: flex;
  align-items: center;
  gap: 4px;
  padding: 10px 14px;
  border: 1px solid var(--color-border);
  border-radius: var(--radius-full);
  background: var(--color-bg-elevated);
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  color: var(--color-text-primary);
  cursor: pointer;
  transition: all var(--transition-base);
  box-shadow: var(--shadow-md);
  font-size: 14px;
}

.theme-toggle-btn:hover {
  border-color: var(--color-accent);
  box-shadow: var(--shadow-glow-sm);
  transform: scale(1.05);
}

.toggle-emoji {
  font-size: 18px;
  line-height: 1;
}

.toggle-chevron {
  opacity: 0.5;
  transition: transform var(--transition-fast);
}

.theme-switcher--open .toggle-chevron {
  transform: rotate(180deg);
}

/* ===== Panel ===== */
.theme-panel {
  position: absolute;
  bottom: calc(100% + 12px);
  right: 0;
  width: 280px;
  background: var(--color-bg-elevated);
  backdrop-filter: blur(20px) saturate(1.5);
  -webkit-backdrop-filter: blur(20px) saturate(1.5);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-lg);
  box-shadow: var(--shadow-xl);
  overflow: hidden;
}

.panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 14px 16px;
  border-bottom: 1px solid var(--color-border);
}

.panel-title {
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-primary);
  font-family: var(--font-display);
}

.panel-close {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 24px;
  height: 24px;
  border: none;
  border-radius: 50%;
  background: transparent;
  color: var(--color-text-tertiary);
  cursor: pointer;
  transition: all var(--transition-fast);
}

.panel-close:hover {
  background: var(--color-surface);
  color: var(--color-text-primary);
}

/* ===== Theme List ===== */
.theme-list {
  padding: 8px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.theme-item {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border: none;
  border-radius: var(--radius-sm);
  background: transparent;
  cursor: pointer;
  transition: all var(--transition-fast);
  width: 100%;
  text-align: left;
}

.theme-item:hover {
  background: var(--color-surface);
}

.theme-item--active {
  background: var(--color-accent-soft);
}

/* Preview dot */
.theme-preview {
  width: 36px;
  height: 36px;
  border-radius: var(--radius-sm);
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  border: 1px solid var(--color-border);
}

.theme-preview-emoji {
  font-size: 16px;
  line-height: 1;
}

.theme-preview--dark-cinematic {
  background: #0c0c14;
  border-color: #6366f1;
}

.theme-preview--light-clean {
  background: #f5f7fb;
  border-color: #2563eb;
}

.theme-preview--cyberpunk {
  background: #050508;
  border-color: #39ff14;
}

.theme-preview--nature-earth {
  background: #f9f5ee;
  border-color: #c4703f;
}

.theme-preview--midnight-ocean {
  background: #060b16;
  border-color: #d4a050;
}

.theme-info {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 1px;
}

.theme-name {
  font-size: 13px;
  font-weight: 500;
  color: var(--color-text-primary);
}

.theme-desc {
  font-size: 11px;
  color: var(--color-text-tertiary);
}

.theme-check {
  color: var(--color-accent);
  flex-shrink: 0;
}

/* ===== Transition ===== */
.theme-panel-enter-active,
.theme-panel-leave-active {
  transition: all 0.2s cubic-bezier(0.4, 0, 0.2, 1);
}

.theme-panel-enter-from,
.theme-panel-leave-to {
  opacity: 0;
  transform: translateY(8px) scale(0.96);
}
</style>
