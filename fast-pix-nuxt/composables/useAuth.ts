export const useAuth = () => {
  const authStore = useAuthStore()
  const router = useRouter()

  const ensureReady = async () => {
    if (authStore.isReady) return
    await new Promise<void>((resolve) => {
      const stop = watch(
        () => authStore.isReady,
        (ready) => {
          if (ready) {
            stop()
            resolve()
          }
        },
        { immediate: true }
      )
    })
  }

  const login = async (): Promise<boolean> => {
    await ensureReady()
    if (!authStore.keycloak) return false

    await authStore.keycloak.login({
      redirectUri: `${window.location.origin}/`,
    })
    return true
  }

  const logout = async () => {
    const keycloak = authStore.keycloak
    authStore.clear()

    if (keycloak) {
      await keycloak.logout({
        redirectUri: `${window.location.origin}/login`,
      })
      return
    }

    router.push('/login')
  }

  const checkAuth = async (): Promise<boolean> => {
    await ensureReady()
    return authStore.isTokenValid
  }

  return {
    login,
    logout,
    checkAuth,
    ensureReady,
    isAuthenticated: computed(() => authStore.isAuthenticated && authStore.isTokenValid),
    token: computed(() => authStore.token),
    user: computed(() => ({
      name: authStore.userName,
      email: authStore.userEmail,
      subject: authStore.subject,
    })),
  }
}
