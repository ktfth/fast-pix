/**
 * Composable para gerenciamento de autenticação com Keycloak.
 * 
 * Fornece métodos para login, logout e verificação de autenticação,
 * além de estado reativo do usuário autenticado.
 * 
 * @returns {Object} Métodos e estado de autenticação
 * @property {Function} login - Redireciona para página de login do Keycloak
 * @property {Function} logout - Realiza logout e limpa sessão
 * @property {Function} checkAuth - Verifica se usuário está autenticado com token válido
 * @property {Function} ensureReady - Aguarda inicialização do Keycloak
 * @property {ComputedRef<boolean>} isAuthenticated - Indica se usuário está autenticado
 * @property {ComputedRef<string | null>} token - Token JWT atual ou null
 * @property {ComputedRef<Object>} user - Dados do usuário (name, email, subject)
 * 
 * @example
 * ```typescript
 * const { login, isAuthenticated, user } = useAuth()
 * 
 * // Verificar autenticação
 * if (!isAuthenticated.value) {
 *   await login()
 * }
 * 
 * // Acessar dados do usuário
 * console.log(user.value.name)
 * ```
 */
export const useAuth = () => {
  const authStore = useAuthStore()
  const router = useRouter()

  /**
   * Aguarda até que o Keycloak esteja completamente inicializado.
   * 
   * @returns {Promise<void>}
   */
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

  /**
   * Inicia o fluxo de login redirecionando para o Keycloak.
   * 
   * @returns {Promise<boolean>} True se redirecionamento foi iniciado
   */
  const login = async (): Promise<boolean> => {
    await ensureReady()
    if (!authStore.keycloak) return false

    await authStore.keycloak.login({
      redirectUri: `${window.location.origin}/`,
    })
    return true
  }

  /**
   * Realiza logout do usuário, limpando sessão e redirecionando.
   * 
   * @returns {Promise<void>}
   */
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

  /**
   * Verifica se o usuário está autenticado com token válido.
   * 
   * @returns {Promise<boolean>} True se autenticado
   */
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
