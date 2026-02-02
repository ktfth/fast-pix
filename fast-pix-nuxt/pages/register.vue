<template>
  <div class="flex items-center justify-center min-h-screen bg-gradient-to-br from-purple-500 to-purple-700">
    <Card class="w-full max-w-2xl">
      <template #header>
        <div class="text-center pt-6">
          <i class="pi pi-key text-6xl text-purple-600 mb-4"></i>
          <h1 class="text-3xl font-bold text-gray-800">Registrar Novo Cliente API</h1>
          <p class="text-gray-600 mt-2">Crie credenciais para acessar a API FastPix</p>
        </div>
      </template>

      <template #content>
        <div v-if="!registrationSuccess">
          <form @submit.prevent="handleRegister" class="space-y-4">
            <div class="flex flex-col gap-2">
              <label for="name" class="font-semibold">Nome da Aplicação *</label>
              <InputText 
                id="name"
                v-model="form.name"
                placeholder="Ex: Meu Sistema de Vendas"
                :class="{ 'p-invalid': errors.name }"
              />
              <small v-if="errors.name" class="p-error">{{ errors.name }}</small>
            </div>

            <div class="flex flex-col gap-2">
              <label for="clientId" class="font-semibold">Client ID *</label>
              <InputText 
                id="clientId"
                v-model="form.clientId"
                placeholder="Ex: meu-sistema-vendas"
                :class="{ 'p-invalid': errors.clientId }"
              />
              <small class="text-gray-600">Identificador único para sua aplicação (somente letras, números e hífen)</small>
              <small v-if="errors.clientId" class="p-error">{{ errors.clientId }}</small>
            </div>

            <div class="flex flex-col gap-2">
              <label for="clientSecret" class="font-semibold">Client Secret *</label>
              <Password 
                id="clientSecret"
                v-model="form.clientSecret"
                placeholder="Digite uma senha segura"
                :feedback="true"
                toggleMask
                :class="{ 'p-invalid': errors.clientSecret }"
              />
              <small class="text-gray-600">Senha para autenticação (mínimo 8 caracteres)</small>
              <small v-if="errors.clientSecret" class="p-error">{{ errors.clientSecret }}</small>
            </div>

            <div class="bg-yellow-50 border border-yellow-200 rounded p-4">
              <h4 class="font-semibold text-yellow-800 mb-2">
                <i class="pi pi-exclamation-triangle mr-2"></i>
                Atenção
              </h4>
              <p class="text-sm text-yellow-700">
                Esta funcionalidade está em desenvolvimento. No momento, novos clientes API devem ser
                criados diretamente no banco de dados. Em breve, este formulário estará funcional.
              </p>
            </div>

            <Button 
              type="submit" 
              label="Registrar Cliente" 
              icon="pi pi-check"
              class="w-full"
              :loading="loading"
              disabled
            />
          </form>

          <div class="mt-6 text-center">
            <p class="text-sm text-gray-600">Já tem credenciais?</p>
            <Button 
              label="Fazer Login" 
              text
              @click="router.push('/login')"
            />
          </div>
        </div>

        <div v-else class="text-center space-y-4">
          <div class="bg-green-50 border border-green-200 rounded p-6">
            <i class="pi pi-check-circle text-6xl text-green-600 mb-4"></i>
            <h3 class="text-2xl font-bold text-green-800 mb-2">Cliente Registrado!</h3>
            <p class="text-gray-700 mb-4">Guarde suas credenciais em um local seguro:</p>
            
            <div class="bg-white border rounded p-4 text-left space-y-2">
              <div>
                <p class="text-sm text-gray-600">Client ID</p>
                <p class="font-mono font-semibold">{{ registeredCredentials.clientId }}</p>
              </div>
              <div>
                <p class="text-sm text-gray-600">Client Secret</p>
                <p class="font-mono font-semibold">{{ registeredCredentials.clientSecret }}</p>
              </div>
            </div>

            <div class="bg-red-50 border border-red-200 rounded p-3 mt-4">
              <p class="text-sm text-red-700">
                <i class="pi pi-exclamation-circle mr-2"></i>
                Por segurança, o Client Secret não será exibido novamente!
              </p>
            </div>
          </div>

          <Button 
            label="Ir para Login" 
            icon="pi pi-sign-in"
            @click="router.push('/login')"
          />
        </div>
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { CreateApiClientRequest } from '~/types/api'

definePageMeta({
  layout: false,
})

const router = useRouter()
const toast = useToast()

const form = ref({
  name: '',
  clientId: '',
  clientSecret: '',
})

const errors = ref({
  name: '',
  clientId: '',
  clientSecret: '',
})

const loading = ref(false)
const registrationSuccess = ref(false)
const registeredCredentials = ref({
  clientId: '',
  clientSecret: '',
})

const validate = (): boolean => {
  errors.value = { name: '', clientId: '', clientSecret: '' }
  let isValid = true

  if (!form.value.name.trim()) {
    errors.value.name = 'Nome é obrigatório'
    isValid = false
  }

  if (!form.value.clientId.trim()) {
    errors.value.clientId = 'Client ID é obrigatório'
    isValid = false
  } else if (!/^[a-z0-9-]+$/.test(form.value.clientId)) {
    errors.value.clientId = 'Client ID deve conter apenas letras minúsculas, números e hífen'
    isValid = false
  }

  if (!form.value.clientSecret.trim()) {
    errors.value.clientSecret = 'Client Secret é obrigatório'
    isValid = false
  } else if (form.value.clientSecret.length < 8) {
    errors.value.clientSecret = 'Client Secret deve ter no mínimo 8 caracteres'
    isValid = false
  }

  return isValid
}

const handleRegister = async () => {
  if (!validate()) return

  loading.value = true

  try {
    // TODO: Implementar endpoint de registro na API
    // const response = await $fetch('/api/clients/register', {
    //   method: 'POST',
    //   body: {
    //     name: form.value.name,
    //     clientId: form.value.clientId,
    //     clientSecret: form.value.clientSecret,
    //   }
    // })

    // Por enquanto, apenas simula sucesso
    await new Promise(resolve => setTimeout(resolve, 1000))

    registeredCredentials.value = {
      clientId: form.value.clientId,
      clientSecret: form.value.clientSecret,
    }
    
    registrationSuccess.value = true

    toast.add({
      severity: 'success',
      summary: 'Sucesso',
      detail: 'Cliente API registrado com sucesso!',
      life: 3000,
    })
  } catch (error: any) {
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: error.message || 'Erro ao registrar cliente',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}
</script>
