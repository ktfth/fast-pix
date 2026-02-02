import type { 
  LoginRequest, 
  TokenResponse,
  PixChargeRequest,
  PixChargeResponse,
  ChargeListResponse,
  ChargeDetailsResponse,
  DashboardStats,
} from '~/types/api'

export const useAuth = () => {
  const authStore = useAuthStore()
  const config = useRuntimeConfig()
  const router = useRouter()

  const login = async (credentials: LoginRequest): Promise<boolean> => {
    try {
      const response = await $fetch<TokenResponse>('/auth/token', {
        baseURL: config.public.apiBaseUrl,
        method: 'POST',
        body: credentials,
      })

      authStore.setToken(response)
      return true
    } catch (error) {
      console.error('Login failed:', error)
      return false
    }
  }

  const logout = () => {
    authStore.logout()
    router.push('/login')
  }

  const checkAuth = () => {
    authStore.loadFromStorage()
    return authStore.isTokenValid
  }

  return {
    login,
    logout,
    checkAuth,
    isAuthenticated: computed(() => authStore.isAuthenticated),
    token: computed(() => authStore.token),
  }
}
