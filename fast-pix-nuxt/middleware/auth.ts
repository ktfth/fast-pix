export default defineNuxtRouteMiddleware(async (to) => {
  const auth = useAuth()

  await auth.ensureReady()

  const isAuthenticated = auth.isAuthenticated.value

  if (!isAuthenticated && !['/login', '/register'].includes(to.path)) {
    return navigateTo('/login')
  }

  if (isAuthenticated && ['/login', '/register'].includes(to.path)) {
    return navigateTo('/')
  }
})
