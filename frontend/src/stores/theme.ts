import { ref, computed } from 'vue'
import { defineStore } from 'pinia'

export interface ThemeOption {
  id: string
  name: string
  emoji: string
  description: string
}

export const THEMES: ThemeOption[] = [
  { id: 'dark-cinematic', name: '暗色电影', emoji: '🎬', description: '深色靛蓝电影级主题' },
  { id: 'light-clean',    name: '清新白昼', emoji: '☀️', description: '明亮干净的日间主题' },
  { id: 'cyberpunk',      name: '赛博朋克', emoji: '⚡', description: '霓虹青紫的赛博风格' },
  { id: 'nature-earth',   name: '大地自然', emoji: '🌿', description: '温暖朴实的自然风格' },
  { id: 'midnight-ocean', name: '深海午夜', emoji: '🌊', description: '深邃海洋的蓝色系主题' },
]

const STORAGE_KEY = 'videohub-theme'

export const useThemeStore = defineStore('theme', () => {
  const currentTheme = ref<string>(loadSavedTheme())

  function loadSavedTheme(): string {
    try {
      const saved = localStorage.getItem(STORAGE_KEY)
      if (saved && THEMES.some(t => t.id === saved)) return saved
    } catch {}
    return 'dark-cinematic'
  }

  function applyTheme(themeId: string) {
    document.documentElement.setAttribute('data-theme', themeId)
    try {
      localStorage.setItem(STORAGE_KEY, themeId)
    } catch {}
    currentTheme.value = themeId
  }

  function init() {
    applyTheme(currentTheme.value)
  }

  function setTheme(themeId: string) {
    if (currentTheme.value === themeId) return
    applyTheme(themeId)
  }

  const currentThemeInfo = computed(() => {
    return THEMES.find(t => t.id === currentTheme.value) || THEMES[0]
  })

  return {
    currentTheme,
    currentThemeInfo,
    setTheme,
    init,
    THEMES
  }
})
