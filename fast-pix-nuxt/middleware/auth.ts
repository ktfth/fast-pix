export default defineNuxtRouteMiddleware((to, from) => {
  // Skip se estiver indo para a mesma rota
  if (to.path === from.path) return
  
  const auth = useAuth()

  // Carrega do storage apenas uma vez
  if (!auth.isAuthenticated.value) {
    auth.checkAuth()
  }

  // Se não está autenticado e não está na página de login
  if (!auth.isAuthenticated.value && to.path !== '/login' && to.path !== '/register') {
    return navigateTo('/login')
  }

  // Se está autenticado e tenta acessar login, redireciona para dashboard
  if (auth.isAuthenticated.value && (to.path === '/login' || to.path === '/register')) {
    return navigateTo('/')
  }
})
