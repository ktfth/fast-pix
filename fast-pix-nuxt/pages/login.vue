<template>
  <div class="relative min-h-screen overflow-hidden bg-gradient-to-br from-slate-950 via-slate-900 to-slate-800 text-white">
    <div class="absolute inset-0 opacity-30" aria-hidden="true">
      <div class="absolute -top-24 right-0 h-72 w-72 rounded-full bg-sky-500 blur-3xl"></div>
      <div class="absolute bottom-0 left-0 h-80 w-80 rounded-full bg-emerald-400 blur-3xl"></div>
    </div>

    <div class="relative mx-auto flex min-h-screen max-w-6xl flex-col items-center justify-center gap-12 px-6 py-16 lg:flex-row">
      <div class="max-w-xl space-y-6">
        <div class="flex items-center gap-3 text-sky-300">
          <i class="pi pi-bolt text-3xl"></i>
          <span class="uppercase tracking-[0.3em] text-xs">FastPix Platform</span>
        </div>
        <h1 class="text-4xl font-semibold leading-tight md:text-5xl">
          Controle total das cobrancas Pix com seguranca empresarial
        </h1>
        <p class="text-lg text-slate-200">
          O novo painel FastPix integra Keycloak, controles no Kong e inteligencia operacional para seu time.
        </p>
        <div class="grid gap-4 sm:grid-cols-2">
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4">
            <p class="text-sm uppercase tracking-wide text-slate-300">Autenticacao</p>
            <p class="text-base font-semibold">Keycloak SSO + escopos</p>
          </div>
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4">
            <p class="text-sm uppercase tracking-wide text-slate-300">Gateway</p>
            <p class="text-base font-semibold">Kong com rotas externas enxutas</p>
          </div>
        </div>
      </div>

      <div class="w-full max-w-md rounded-3xl border border-white/10 bg-white/10 p-8 shadow-2xl backdrop-blur">
        <div class="text-center">
          <i class="pi pi-shield text-5xl text-sky-300"></i>
          <h2 class="mt-4 text-2xl font-semibold">Entrar no FastPix Admin</h2>
          <p class="mt-2 text-sm text-slate-200">
            Autentique-se com sua conta corporativa do Keycloak.
          </p>
        </div>

        <div class="mt-6 space-y-4">
          <Button
            label="Entrar com Keycloak"
            icon="pi pi-lock"
            class="w-full"
            severity="primary"
            :loading="loading"
            @click="handleLogin"
          />
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4 text-sm text-slate-200">
            <p class="font-semibold">Conta de demo</p>
            <p class="font-mono text-xs">fastpix-admin / fastpix</p>
          </div>
          <div v-if="errorMessage" class="rounded-2xl border border-red-300/30 bg-red-500/10 p-3 text-sm text-red-100">
            <i class="pi pi-exclamation-triangle mr-2"></i>
            {{ errorMessage }}
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
const auth = useAuth()

definePageMeta({
  layout: false,
})

const loading = ref(false)
const errorMessage = ref('')

onMounted(async () => {
  await auth.ensureReady()
  if (auth.isAuthenticated.value) {
    await navigateTo('/')
  }
})

const handleLogin = async () => {
  loading.value = true
  errorMessage.value = ''

  try {
    await auth.login()
  } catch (error: any) {
    errorMessage.value = error?.message || 'Nao foi possivel iniciar o login. Tente novamente.'
  } finally {
    loading.value = false
  }
}
</script>
