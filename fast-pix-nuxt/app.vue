<template>
  <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>
</template>

<script setup lang="ts">
const auth = useAuth()

// Carrega autenticação do storage ao iniciar
onMounted(() => {
  auth.checkAuth()
})
</script>
