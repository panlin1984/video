import apiClient from './request'
import type { CategoryDto, CategoryDetailDto, CreateCategoryRequest, UpdateCategoryRequest } from '@/types/api'

export function getCategories() {
  return apiClient.get<CategoryDto[]>('/categories')
}

export function getCategory(id: number) {
  return apiClient.get<CategoryDetailDto>(`/categories/${id}`)
}

export function createCategory(data: CreateCategoryRequest) {
  return apiClient.post('/categories', data)
}

export function updateCategory(id: number, data: UpdateCategoryRequest) {
  return apiClient.put(`/categories/${id}`, data)
}

export function deleteCategory(id: number) {
  return apiClient.delete(`/categories/${id}`)
}
