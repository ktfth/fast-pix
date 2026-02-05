<template>
  <div class="mx-auto flex min-h-[70vh] max-w-lg flex-col items-center justify-center text-center">
    <div class="glass-card rounded-3xl px-10 py-12">
      <div class="mx-auto flex h-16 w-16 items-center justify-center rounded-2xl bg-slate-900 text-white">
        <i class="pi pi-lock text-2xl"></i>
      </div>
      <h1 class="mt-6 text-2xl font-semibold">Cadastro centralizado</h1>
      <p class="mt-2 text-slate-600">
        O acesso ao FastPix agora e gerenciado pelo Keycloak. Solicite sua conta ao time interno.
      </p>
      <Button class="mt-6" label="Ir para login" icon="pi pi-arrow-right" @click="router.push('/login')" />
    </div>
  </div>
</template>

<script setup lang="ts">
const router = useRouter()

definePageMeta({
  layout: 'default',
})
</script>
