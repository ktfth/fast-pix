<template>
  <div class="min-h-screen">
    <header v-if="isAuthenticated" class="sticky top-0 z-30 border-b border-white/50 bg-white/70 backdrop-blur">
      <div class="mx-auto flex w-full max-w-6xl items-center justify-between px-6 py-4">
        <div class="flex items-center gap-3">
          <div class="flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-sky-500 to-indigo-500 text-white shadow-lg">
            <i class="pi pi-bolt text-2xl"></i>
          </div>
          <div>
            <p class="text-xs uppercase tracking-[0.2em] text-slate-500">FastPix Admin</p>
            <p class="text-lg font-semibold">Operacoes e monitoramento</p>
          </div>
        </div>

        <div class="flex items-center gap-6">
          <nav class="hidden items-center gap-4 md:flex">
            <Button label="Dashboard" text @click="router.push('/')" />
            <Button label="Nova Cobranca" text @click="router.push('/charges/create')" />
            <Button label="Historico" text @click="router.push('/charges')" />
            <Button label="Open Finance" text @click="router.push('/open-finance/validate')" />
          </nav>
          <div class="flex items-center gap-3 rounded-full border border-slate-200 bg-white px-4 py-2 shadow-sm">
            <div class="flex h-9 w-9 items-center justify-center rounded-full bg-slate-900 text-white">
              <i class="pi pi-user"></i>
            </div>
            <div class="hidden flex-col text-xs text-slate-500 sm:flex">
              <span class="font-semibold text-slate-700">{{ user.name || 'Usuario' }}</span>
              <span>{{ user.email || 'Keycloak' }}</span>
            </div>
            <Button icon="pi pi-sign-out" text severity="danger" @click="handleLogout" />
          </div>
        </div>
      </div>

      <div class="mx-auto w-full max-w-6xl px-6 pb-4 md:hidden">
        <div class="flex flex-wrap gap-2">
          <Button label="Dashboard" size="small" outlined @click="router.push('/')" />
          <Button label="Nova" size="small" outlined @click="router.push('/charges/create')" />
          <Button label="Historico" size="small" outlined @click="router.push('/charges')" />
          <Button label="Open Finance" size="small" outlined @click="router.push('/open-finance/validate')" />
        </div>
      </div>
    </header>

    <main :class="{ 'mx-auto max-w-6xl px-6 py-10': isAuthenticated }">
      <slot />
    </main>

    <Toast />
  </div>
</template>

<script setup lang="ts">
const auth = useAuth()
const router = useRouter()

const isAuthenticated = computed(() => auth.isAuthenticated.value)
const user = computed(() => auth.user.value)

const handleLogout = () => {
  auth.logout()
}
</script>
