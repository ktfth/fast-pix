import { defineStore } from 'pinia'
import type { TokenResponse } from '~/types/api'

interface AuthState {
  token: string | null
  expiresAt: string | null
  isAuthenticated: boolean
}

export const useAuthStore = defineStore('auth', {
  state: (): AuthState => ({
    token: null,
    expiresAt: null,
    isAuthenticated: false,
  }),

  getters: {
    isTokenValid: (state): boolean => {
      if (!state.token || !state.expiresAt) return false
      return new Date(state.expiresAt) > new Date()
    },
  },

  actions: {
    setToken(tokenResponse: TokenResponse) {
      this.token = tokenResponse.accessToken
      const expiresAt = new Date()
      expiresAt.setSeconds(expiresAt.getSeconds() + tokenResponse.expiresIn - 60)
      this.expiresAt = expiresAt.toISOString()
      this.isAuthenticated = true

      // Salvar no localStorage
      if (process.client) {
        localStorage.setItem('authToken', this.token)
        localStorage.setItem('authExpiresAt', this.expiresAt)
      }
    },

    loadFromStorage() {
      if (process.client) {
        const token = localStorage.getItem('authToken')
        const expiresAt = localStorage.getItem('authExpiresAt')

        if (token && expiresAt) {
          this.token = token
          this.expiresAt = expiresAt
          this.isAuthenticated = this.isTokenValid
        }
      }
    },

    logout() {
      this.token = null
      this.expiresAt = null
      this.isAuthenticated = false

      if (process.client) {
        localStorage.removeItem('authToken')
        localStorage.removeItem('authExpiresAt')
      }
    },
  },
})
