import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import type { UserDto, AuthResponse } from '@/types/api'
import { login as apiLogin, register as apiRegister, refreshToken as apiRefresh } from '@/api/auth'

export const useAuthStore = defineStore('auth', () => {
  const accessToken = ref<string | null>(localStorage.getItem('accessToken'))
  const refreshToken = ref<string | null>(localStorage.getItem('refreshToken'))
  const user = ref<UserDto | null>(
    localStorage.getItem('user') ? JSON.parse(localStorage.getItem('user')!) : null
  )

  const isLoggedIn = computed(() => !!accessToken.value)
  const isAdmin = computed(() => user.value?.Role === 'Admin')
  const username = computed(() => user.value?.Username || '')

  function setTokens(access: string, refresh: string) {
    accessToken.value = access
    refreshToken.value = refresh
    localStorage.setItem('accessToken', access)
    localStorage.setItem('refreshToken', refresh)
  }

  function setUser(u: UserDto) {
    user.value = u
    localStorage.setItem('user', JSON.stringify(u))
  }

  async function login(usernameOrEmail: string, password: string) {
    const res = await apiLogin({ UsernameOrEmail: usernameOrEmail, Password: password })
    const data = res.data
    setTokens(data.AccessToken, data.RefreshToken)
    setUser(data.User)
    return data
  }

  async function register(username: string, email: string, password: string) {
    const res = await apiRegister({ Username: username, Email: email, Password: password })
    const data = res.data
    setTokens(data.AccessToken, data.RefreshToken)
    setUser(data.User)
    return data
  }

  function logout() {
    accessToken.value = null
    refreshToken.value = null
    user.value = null
    localStorage.removeItem('accessToken')
    localStorage.removeItem('refreshToken')
    localStorage.removeItem('user')
  }

  return {
    accessToken,
    refreshToken,
    user,
    isLoggedIn,
    isAdmin,
    username,
    setTokens,
    setUser,
    login,
    register,
    logout
  }
})
