<template>
  <div class="flex items-center justify-center min-h-screen bg-gradient-to-br from-blue-500 to-blue-700">
    <Card class="w-full max-w-md">
      <template #header>
        <div class="text-center pt-6">
          <i class="pi pi-bolt text-6xl text-blue-600 mb-4"></i>
          <h1 class="text-3xl font-bold text-gray-800">FastPix Admin</h1>
          <p class="text-gray-600 mt-2">Entre com suas credenciais</p>
        </div>
      </template>

      <template #content>
        <form @submit.prevent="handleLogin" class="space-y-4">
          <div class="flex flex-col gap-2">
            <label for="clientId" class="font-semibold">Client ID</label>
            <InputText 
              id="clientId"
              v-model="credentials.clientId"
              placeholder="Digite seu Client ID"
              :class="{ 'p-invalid': errors.clientId }"
            />
            <small v-if="errors.clientId" class="p-error">{{ errors.clientId }}</small>
          </div>

          <div class="flex flex-col gap-2">
            <label for="clientSecret" class="font-semibold">Client Secret</label>
            <Password 
              id="clientSecret"
              v-model="credentials.clientSecret"
              placeholder="Digite seu Client Secret"
              :feedback="false"
              toggleMask
              :class="{ 'p-invalid': errors.clientSecret }"
            />
            <small v-if="errors.clientSecret" class="p-error">{{ errors.clientSecret }}</small>
          </div>

          <Button 
            type="submit" 
            label="Entrar" 
            icon="pi pi-sign-in"
            class="w-full"
            :loading="loading"
            severity="primary"
          />
        </form>

        <div v-if="errorMessage" class="mt-4 p-3 bg-red-50 border border-red-200 rounded text-red-700 text-sm">
          <i class="pi pi-exclamation-triangle mr-2"></i>
          {{ errorMessage }}
        </div>
      </template>

      <template #footer>
        <div class="text-center text-sm text-gray-600">
          <p>Credenciais padrão de desenvolvimento:</p>
          <p class="font-mono text-xs mt-1">dev-client / dev-client-secret</p>
        </div>
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'

definePageMeta({
  layout: false,
})

const auth = useAuth()
const router = useRouter()
const toast = useToast()

const credentials = ref({
  clientId: '',
  clientSecret: '',
})

const errors = ref({
  clientId: '',
  clientSecret: '',
})

const loading = ref(false)
const errorMessage = ref('')

const validate = (): boolean => {
  errors.value = { clientId: '', clientSecret: '' }
  let isValid = true

  if (!credentials.value.clientId) {
    errors.value.clientId = 'Client ID é obrigatório'
    isValid = false
  }

  if (!credentials.value.clientSecret) {
    errors.value.clientSecret = 'Client Secret é obrigatório'
    isValid = false
  }

  return isValid
}

const handleLogin = async () => {
  if (!validate()) return

  loading.value = true
  errorMessage.value = ''

  try {
    const success = await auth.login(credentials.value)

    if (success) {
      toast.add({ 
        severity: 'success', 
        summary: 'Login realizado', 
        detail: 'Bem-vindo ao FastPix Admin!',
        life: 3000 
      })
      router.push('/')
    } else {
      errorMessage.value = 'Credenciais inválidas. Verifique seus dados e tente novamente.'
    }
  } catch (error: any) {
    errorMessage.value = error.message || 'Erro ao realizar login. Tente novamente.'
  } finally {
    loading.value = false
  }
}
</script>
