import apiClient from './request'
import type { InitUploadRequest, InitUploadResponse, UploadStatusResponse, CompleteUploadRequest } from '@/types/api'

export function initUpload(data: InitUploadRequest) {
  return apiClient.post<InitUploadResponse>('/upload/init', data)
}

export function getUploadStatus(uploadId: string) {
  return apiClient.get<UploadStatusResponse>(`/upload/${uploadId}/status`)
}

export function uploadChunk(uploadId: string, chunkIndex: number, file: Blob) {
  const formData = new FormData()
  formData.append('uploadId', uploadId)
  formData.append('chunkIndex', chunkIndex.toString())
  formData.append('file', file)
  return apiClient.post('/upload/chunk', formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
    timeout: 120_000 // 2 minutes per chunk upload
  })
}

export function completeUpload(data: CompleteUploadRequest) {
  return apiClient.post('/upload/complete', data, {
    timeout: 30_000 // 30s for complete request
  })
}

export function cancelUpload(uploadId: string) {
  return apiClient.delete(`/upload/${uploadId}/cancel`)
}
