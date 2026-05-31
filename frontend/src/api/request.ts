import axios, { type AxiosInstance, type InternalAxiosRequestConfig } from 'axios'
import type { RefreshTokenRequest, AuthResponse } from '@/types/api'
import { useAuthStore } from '@/stores/auth'

// 扩展 InternalAxiosRequestConfig，添加 _retry 标记
interface RetryableConfig extends InternalAxiosRequestConfig {
  _retry?: boolean
}

const apiClient: AxiosInstance = axios.create({
  baseURL: '/api',
  headers: {
    'Content-Type': 'application/json'
  }
})

// 请求拦截器：注入 JWT
apiClient.interceptors.request.use((config) => {
  const authStore = useAuthStore()
  if (authStore.accessToken) {
    config.headers = config.headers || {}
    config.headers.Authorization = `Bearer ${authStore.accessToken}`
  }
  return config
})

// 响应拦截器：401 自动刷新 token（队列机制）
let isRefreshing = false
let refreshSubscribers: Array<(token: string) => void> = []

function onRefreshed(token: string) {
  refreshSubscribers.forEach((cb) => cb(token))
  refreshSubscribers = []
}

function addSubscriber(callback: (token: string) => void) {
  refreshSubscribers.push(callback)
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config as RetryableConfig
    const authStore = useAuthStore()

    // 401 且不是刷新请求本身
    if (error.response?.status === 401 && !originalRequest._retry) {
      if (isRefreshing) {
        // 已在刷新中，加入队列等待
        return new Promise((resolve) => {
          addSubscriber((token: string) => {
            originalRequest.headers = originalRequest.headers || {}
            originalRequest.headers.Authorization = `Bearer ${token}`
            resolve(apiClient(originalRequest))
          })
        })
      }

      originalRequest._retry = true
      isRefreshing = true

      try {
        const refreshData: RefreshTokenRequest = { Token: authStore.refreshToken! }
        const res = await axios.post<AuthResponse>('/api/auth/refresh', refreshData, {
          baseURL: '/api',
          headers: { 'Content-Type': 'application/json' }
        })

        const newToken = res.data.AccessToken
        authStore.setTokens(newToken, res.data.RefreshToken)
        onRefreshed(newToken)

        // 重试原请求
        originalRequest.headers = originalRequest.headers || {}
        originalRequest.headers.Authorization = `Bearer ${newToken}`
        return apiClient(originalRequest)
      } catch (refreshError) {
        // 刷新失败，清除状态并跳转登录页
        authStore.logout()
        window.location.href = '/login'
        return Promise.reject(refreshError)
      } finally {
        isRefreshing = false
      }
    }

    return Promise.reject(error)
  }
)

export default apiClient
