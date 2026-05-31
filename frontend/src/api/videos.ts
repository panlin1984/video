import apiClient from './request'
import type { VideoListItem, VideoDetail, VideoQueryParams, PagedResult, UpdateVideoRequest, UpdateVideoStatusRequest, BatchDeleteRequest, BatchUpdateCategoryRequest } from '@/types/api'

export function getVideos(params: VideoQueryParams) {
  return apiClient.get<PagedResult<VideoListItem>>('/videos', { params })
}

export function getVideo(id: string) {
  return apiClient.get<VideoDetail>(`/videos/${id}`)
}

export function updateVideo(id: string, data: UpdateVideoRequest) {
  return apiClient.put(`/videos/${id}`, data)
}

export function deleteVideo(id: string) {
  return apiClient.delete(`/videos/${id}`)
}

export function recordView(id: string) {
  return apiClient.post(`/videos/${id}/view`)
}

export function batchDelete(data: BatchDeleteRequest) {
  return apiClient.post('/videos/batch-delete', data)
}

export function batchUpdateCategory(data: BatchUpdateCategoryRequest) {
  return apiClient.post('/videos/batch-update-category', data)
}

export function changeVideoStatus(id: string, data: UpdateVideoStatusRequest) {
  return apiClient.post(`/videos/${id}/status`, data)
}

export async function downloadVideo(id: string, fileName: string) {
  const response = await apiClient.get(`/videos/${id}/download`, {
    responseType: 'blob'
  })
  const url = window.URL.createObjectURL(new Blob([response.data]))
  const link = document.createElement('a')
  link.href = url
  link.setAttribute('download', fileName)
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
  window.URL.revokeObjectURL(url)
}
