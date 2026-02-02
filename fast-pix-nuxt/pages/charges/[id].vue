<template>
  <div>
    <Breadcrumb :home="{ icon: 'pi pi-home', to: '/' }" :model="breadcrumbItems" class="mb-4" />

    <div v-if="loading" class="flex justify-center items-center h-64">
      <ProgressSpinner />
    </div>

    <div v-else-if="charge">
      <div class="flex justify-between items-center mb-6">
        <h1 class="text-3xl font-bold text-gray-800">Detalhes da Cobrança</h1>
        <Badge 
          :value="getStatusLabel(charge.status)" 
          :severity="getStatusSeverity(charge.status)"
          class="text-lg"
        />
      </div>

      <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
        <!-- Informações Principais -->
        <Card class="md:col-span-2">
          <template #title>Informações</template>
          <template #content>
            <div class="space-y-4">
              <div class="grid grid-cols-2 gap-4">
                <div>
                  <p class="text-sm text-gray-600">ID</p>
                  <p class="font-mono text-sm">{{ charge.id }}</p>
                </div>
                <div>
                  <p class="text-sm text-gray-600">Status</p>
                  <Badge 
                    :value="getStatusLabel(charge.status)" 
                    :severity="getStatusSeverity(charge.status)"
                  />
                </div>
              </div>

              <div class="grid grid-cols-2 gap-4">
                <div>
                  <p class="text-sm text-gray-600">Nome</p>
                  <p class="font-semibold">{{ charge.name }}</p>
                </div>
                <div>
                  <p class="text-sm text-gray-600">CPF/CNPJ</p>
                  <p class="font-mono">{{ formatCpfCnpj(charge.cpfCnpj) }}</p>
                </div>
              </div>

              <div v-if="charge.email || charge.mobilePhone" class="grid grid-cols-2 gap-4">
                <div v-if="charge.email">
                  <p class="text-sm text-gray-600">Email</p>
                  <p>{{ charge.email }}</p>
                </div>
                <div v-if="charge.mobilePhone">
                  <p class="text-sm text-gray-600">Telefone</p>
                  <p>{{ formatPhone(charge.mobilePhone) }}</p>
                </div>
              </div>

              <div>
                <p class="text-sm text-gray-600">Valor</p>
                <p class="text-3xl font-bold text-green-600">{{ formatCurrency(charge.amount) }}</p>
              </div>

              <div v-if="charge.description">
                <p class="text-sm text-gray-600">Descrição</p>
                <p>{{ charge.description }}</p>
              </div>

              <div v-if="charge.externalReference">
                <p class="text-sm text-gray-600">Referência Externa</p>
                <p class="font-mono text-sm">{{ charge.externalReference }}</p>
              </div>

              <div class="grid grid-cols-2 gap-4">
                <div>
                  <p class="text-sm text-gray-600">Criado em</p>
                  <p>{{ formatDate(charge.createdAt) }}</p>
                </div>
                <div v-if="charge.paidAt">
                  <p class="text-sm text-gray-600">Pago em</p>
                  <p class="text-green-600 font-semibold">{{ formatDate(charge.paidAt) }}</p>
                </div>
              </div>

              <div v-if="charge.expirationDate">
                <p class="text-sm text-gray-600">Expira em</p>
                <p>{{ formatDate(charge.expirationDate) }}</p>
              </div>
            </div>
          </template>
        </Card>

        <!-- QR Code -->
        <Card v-if="charge.encodedImage && charge.status === 'PENDING'">
          <template #title>QR Code PIX</template>
          <template #content>
            <div class="text-center space-y-4">
              <img :src="charge.encodedImage" alt="QR Code" class="mx-auto w-full" />
              <div v-if="charge.payload" class="font-mono text-xs bg-gray-100 p-3 rounded break-all">
                {{ charge.payload }}
              </div>
              <Button 
                label="Copiar Código" 
                icon="pi pi-copy"
                class="w-full"
                @click="copyPayload"
              />
            </div>
          </template>
        </Card>

        <!-- Status Info -->
        <Card v-else>
          <template #title>Status</template>
          <template #content>
            <div class="text-center space-y-4">
              <i 
                :class="getStatusIcon(charge.status)" 
                class="text-6xl"
              ></i>
              <p class="text-xl font-semibold">{{ getStatusLabel(charge.status) }}</p>
              <p class="text-sm text-gray-600">{{ getStatusDescription(charge.status) }}</p>
            </div>
          </template>
        </Card>
      </div>

      <div class="mt-6">
        <Button 
          label="Voltar" 
          icon="pi pi-arrow-left"
          severity="secondary"
          outlined
          @click="router.push('/charges')"
        />
      </div>
    </div>

    <div v-else class="text-center py-12">
      <i class="pi pi-exclamation-triangle text-4xl text-gray-400 mb-4"></i>
      <p class="text-gray-600">Cobrança não encontrada</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { ChargeDetailsResponse } from '~/types/api'

definePageMeta({
  middleware: 'auth',
})

const route = useRoute()
const router = useRouter()
const api = useFastPixApi()
const toast = useToast()

const chargeId = route.params.id as string

const breadcrumbItems = [
  { label: 'Histórico', to: '/charges' },
  { label: 'Detalhes', to: `/charges/${chargeId}` },
]

const charge = ref<ChargeDetailsResponse | null>(null)
const loading = ref(true)
const hasLoaded = ref(false)

const loadCharge = async () => {
  if (hasLoaded.value) return // Já carregou
  
  loading.value = true
  try {
    charge.value = await api.getCharge(chargeId)
    hasLoaded.value = true
  } catch (error: any) {
    console.error('Erro ao carregar cobrança:', error)
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: 'Não foi possível carregar a cobrança',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}

const copyPayload = () => {
  if (charge.value?.payload) {
    navigator.clipboard.writeText(charge.value.payload)
    toast.add({
      severity: 'success',
      summary: 'Copiado!',
      detail: 'Código PIX copiado para a área de transferência',
      life: 2000,
    })
  }
}

const formatCurrency = (value?: number): string => {
  if (value === undefined || value === null) return 'R$ 0,00'
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  }).format(value)
}

const formatCpfCnpj = (value?: string): string => {
  if (!value) return ''
  if (value.length === 11) {
    return value.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4')
  } else if (value.length === 14) {
    return value.replace(/(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})/, '$1.$2.$3/$4-$5')
  }
  return value
}

const formatPhone = (value?: string): string => {
  if (!value) return ''
  if (value.length === 11) {
    return value.replace(/(\d{2})(\d{5})(\d{4})/, '($1) $2-$3')
  } else if (value.length === 10) {
    return value.replace(/(\d{2})(\d{4})(\d{4})/, '($1) $2-$3')
  }
  return value
}

const formatDate = (dateString?: string): string => {
  if (!dateString) return ''
  try {
    return new Date(dateString).toLocaleString('pt-BR')
  } catch {
    return dateString
  }
}

const getStatusLabel = (status?: string): string => {
  if (!status) return 'Desconhecido'
  const labels: Record<string, string> = {
    'PENDING': 'Pendente',
    'PAID': 'Pago',
    'EXPIRED': 'Expirado',
    'CANCELLED': 'Cancelado',
  }
  return labels[status] || status
}

const getStatusSeverity = (status?: string): string => {
  if (!status) return 'info'
  const severities: Record<string, string> = {
    'PENDING': 'warning',
    'PAID': 'success',
    'EXPIRED': 'danger',
    'CANCELLED': 'secondary',
  }
  return severities[status] || 'info'
}

const getStatusIcon = (status?: string): string => {
  if (!status) return 'pi pi-info-circle text-blue-500'
  const icons: Record<string, string> = {
    'PENDING': 'pi pi-clock text-orange-500',
    'PAID': 'pi pi-check-circle text-green-500',
    'EXPIRED': 'pi pi-times-circle text-red-500',
    'CANCELLED': 'pi pi-ban text-gray-500',
  }
  return icons[status] || 'pi pi-info-circle text-blue-500'
}

const getStatusDescription = (status?: string): string => {
  if (!status) return ''
  const descriptions: Record<string, string> = {
    'PENDING': 'Aguardando pagamento',
    'PAID': 'Pagamento confirmado',
    'EXPIRED': 'Prazo de pagamento expirado',
    'CANCELLED': 'Cobrança cancelada',
  }
  return descriptions[status] || ''
}

onMounted(() => {
  loadCharge()
})
</script>
