import apiClient from './request'
import type { RegisterRequest, LoginRequest, AuthResponse } from '@/types/api'

export function register(data: RegisterRequest) {
  return apiClient.post<AuthResponse>('/auth/register', data)
}

export function login(data: LoginRequest) {
  return apiClient.post<AuthResponse>('/auth/login', data)
}

export function refreshToken(token: string) {
  return apiClient.post<AuthResponse>('/auth/refresh', { Token: token })
}

export function logout(token: string) {
  return apiClient.post('/auth/logout', { Token: token })
}
