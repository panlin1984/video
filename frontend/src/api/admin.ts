import apiClient from './request'
import type {
  DashboardOverview,
  DashboardStats,
  StorageUsage,
  TopViewedVideo,
  UploadTrendItem,
  SystemMetrics,
  TranscodeQueueStatus,
  SettingsResponse,
  UpdateSettingsRequest,
  UserListItem,
  ApiKeyItem
} from '@/types/api'

export function getDashboardOverview() {
  return apiClient.get<DashboardOverview>('/admin/dashboard-overview')
}

export function getDashboardStats() {
  return apiClient.get<DashboardStats>('/admin/stats')
}

export function getStorageUsage() {
  return apiClient.get<StorageUsage>('/admin/storage')
}

export function getPendingVideos() {
  return apiClient.get<any[]>('/admin/videos/pending')
}

export function getUploadTrend(days = 30) {
  return apiClient.get<UploadTrendItem[]>('/admin/upload-trend', { params: { days } })
}

export function getTopViewed(count = 10) {
  return apiClient.get<TopViewedVideo[]>('/admin/top-viewed', { params: { count } })
}

export function getTranscodeQueue() {
  return apiClient.get<TranscodeQueueStatus>('/admin/transcode-queue')
}

export function getSystemMetrics() {
  return apiClient.get<SystemMetrics>('/admin/system-metrics')
}

export function retryTranscode(videoId: string) {
  return apiClient.post(`/transcode/${videoId}/retry`)
}

// ===== Settings =====
export function getSettings() {
  return apiClient.get<SettingsResponse>('/admin/settings')
}

export function updateSettings(data: UpdateSettingsRequest) {
  return apiClient.put<SettingsResponse>('/admin/settings', data)
}

export function resetTranscodeSettings() {
  return apiClient.post<SettingsResponse>('/admin/settings/transcode/reset')
}

// ===== User Management =====
export function getUsers(search?: string) {
  return apiClient.get<UserListItem[]>('/admin/users', { params: search ? { search } : {} })
}

export function createUser(data: { Username: string; Email: string; Password: string; Role?: string }) {
  return apiClient.post<any>('/admin/users', data)
}

export function updateUser(id: number, data: { Role?: string; NewPassword?: string }) {
  return apiClient.put<any>(`/admin/users/${id}`, data)
}

export function deleteUser(id: number) {
  return apiClient.delete(`/admin/users/${id}`)
}

// ===== API Keys =====
export function getApiKeys() {
  return apiClient.get<ApiKeyItem[]>('/admin/apikeys')
}

export function createApiKey(data: { Name: string; VideoId?: string | null }) {
  return apiClient.post<ApiKeyItem>('/admin/apikeys', data)
}

export function deleteApiKey(id: number) {
  return apiClient.delete(`/admin/apikeys/${id}`)
}
