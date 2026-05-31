import { createApp } from 'vue'
import { createPinia } from 'pinia'
import ElementPlus from 'element-plus'
import 'element-plus/dist/index.css'
import './styles/global.css'
import router from './router'
import { useThemeStore } from '@/stores/theme'
import App from './App.vue'

const app = createApp(App)
app.use(createPinia())

// Initialize theme before mounting
const themeStore = useThemeStore()
themeStore.init()

app.use(router)
app.use(ElementPlus)
app.mount('#app')
