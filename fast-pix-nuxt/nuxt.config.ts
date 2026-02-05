// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  compatibilityDate: '2024-04-03',
  devtools: { enabled: true },
  
  modules: [
    '@nuxtjs/tailwindcss',
    '@pinia/nuxt',
  ],

  css: [
    'primeicons/primeicons.css',
    '~/assets/css/main.css',
  ],

  runtimeConfig: {
    public: {
      apiBaseUrl: process.env.NUXT_PUBLIC_API_BASE_URL || 'http://localhost:5180',
      keycloakUrl: process.env.NUXT_PUBLIC_KEYCLOAK_URL || 'http://localhost:8081',
      keycloakRealm: process.env.NUXT_PUBLIC_KEYCLOAK_REALM || 'fastpix',
      keycloakClientId: process.env.NUXT_PUBLIC_KEYCLOAK_CLIENT_ID || 'fastpix-admin',
    }
  },

  ssr: false, // SPA mode para simplificar autenticação

  app: {
    head: {
      title: 'FastPix Admin',
      meta: [
        { charset: 'utf-8' },
        { name: 'viewport', content: 'width=device-width, initial-scale=1' },
        { name: 'description', content: 'FastPix Admin Dashboard' }
      ],
    }
  },

  // Otimizações de performance
  experimental: {
    payloadExtraction: false,
  },

  vite: {
    build: {
      rollupOptions: {
        output: {
          manualChunks: {
            'primevue': ['primevue'],
          }
        }
      }
    }
  },
})
