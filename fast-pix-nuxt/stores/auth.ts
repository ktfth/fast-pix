import { defineStore } from 'pinia'
import type Keycloak from 'keycloak-js'

interface AuthState {
  token: string | null
  refreshToken: string | null
  expiresAt: number | null
  isAuthenticated: boolean
  isReady: boolean
  userName: string | null
  userEmail: string | null
  subject: string | null
  keycloak: Keycloak | null
}

export const useAuthStore = defineStore('auth', {
  state: (): AuthState => ({
    token: null,
    refreshToken: null,
    expiresAt: null,
    isAuthenticated: false,
    isReady: false,
    userName: null,
    userEmail: null,
    subject: null,
    keycloak: null,
  }),

  getters: {
    isTokenValid: (state): boolean => {
      if (!state.token || !state.expiresAt) return false
      return state.expiresAt * 1000 > Date.now() + 1000
    },
  },

  actions: {
    setKeycloak(keycloak: Keycloak, authenticated: boolean) {
      this.keycloak = keycloak
      this.isReady = true
      this.syncFromKeycloak(authenticated)
    },

    syncFromKeycloak(authenticated?: boolean) {
      if (!this.keycloak) return

      const tokenParsed = this.keycloak.tokenParsed as Record<string, any> | undefined
      this.token = this.keycloak.token ?? null
      this.refreshToken = this.keycloak.refreshToken ?? null
      this.expiresAt = tokenParsed?.exp ?? null
      this.isAuthenticated = authenticated ?? !!this.keycloak.authenticated
      this.userName = tokenParsed?.preferred_username ?? tokenParsed?.name ?? null
      this.userEmail = tokenParsed?.email ?? null
      this.subject = tokenParsed?.sub ?? null
    },

    async ensureFreshToken(minValiditySeconds: number = 30): Promise<boolean> {
      if (!this.keycloak) return false

      try {
        await this.keycloak.updateToken(minValiditySeconds)
        this.syncFromKeycloak()
        return true
      } catch (error) {
        this.clear()
        return false
      }
    },

    clear() {
      this.token = null
      this.refreshToken = null
      this.expiresAt = null
      this.isAuthenticated = false
      this.userName = null
      this.userEmail = null
      this.subject = null
    },
  },
})
