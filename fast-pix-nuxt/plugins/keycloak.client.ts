import Keycloak from 'keycloak-js'

export default defineNuxtPlugin(async () => {
  if (!process.client) return

  const config = useRuntimeConfig()
  const authStore = useAuthStore()

  const keycloak = new Keycloak({
    url: config.public.keycloakUrl,
    realm: config.public.keycloakRealm,
    clientId: config.public.keycloakClientId,
  })

  try {
    const authenticated = await keycloak.init({
      onLoad: 'check-sso',
      pkceMethod: 'S256',
      checkLoginIframe: false,
      silentCheckSsoRedirectUri: `${window.location.origin}/silent-check-sso.html`,
    })

    authStore.setKeycloak(keycloak, authenticated)
  } catch (error) {
    console.error('Erro ao inicializar Keycloak', error)
    authStore.setKeycloak(keycloak, false)
  }

  keycloak.onAuthSuccess = () => authStore.syncFromKeycloak()
  keycloak.onAuthRefreshSuccess = () => authStore.syncFromKeycloak()
  keycloak.onTokenExpired = async () => {
    await authStore.ensureFreshToken()
  }
  keycloak.onAuthLogout = () => {
    authStore.clear()
  }
})
