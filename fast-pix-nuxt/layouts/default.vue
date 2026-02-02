<template>
  <div class="min-h-screen bg-gray-50">
    <Menubar v-if="isAuthenticated" :model="menuItems" class="mb-4">
      <template #start>
        <div class="flex items-center gap-2 px-4">
          <i class="pi pi-bolt text-2xl text-blue-600"></i>
          <span class="font-bold text-xl">FastPix Admin</span>
        </div>
      </template>
      <template #end>
        <div class="flex items-center gap-3 px-4">
          <span class="text-sm text-gray-600">Dev Client</span>
          <Button 
            icon="pi pi-sign-out" 
            label="Sair" 
            text 
            severity="danger"
            @click="handleLogout" 
          />
        </div>
      </template>
    </Menubar>

    <div :class="{ 'container mx-auto px-4 py-6': isAuthenticated }">
      <slot />
    </div>

    <Toast />
  </div>
</template>

<script setup lang="ts">
const auth = useAuth()
const router = useRouter()

const isAuthenticated = computed(() => auth.isAuthenticated.value)

const menuItems = ref([
  {
    label: 'Dashboard',
    icon: 'pi pi-home',
    command: () => router.push('/'),
  },
  {
    label: 'Nova Cobrança',
    icon: 'pi pi-plus',
    command: () => router.push('/charges/create'),
  },
  {
    label: 'Histórico',
    icon: 'pi pi-list',
    command: () => router.push('/charges'),
  },
  {
    label: 'Open Finance',
    icon: 'pi pi-briefcase',
    command: () => router.push('/open-finance/validate'),
  },
])

const handleLogout = () => {
  auth.logout()
}
</script>
