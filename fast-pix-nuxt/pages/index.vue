<template>
  <div>
    <div class="flex justify-between items-center mb-6">
      <h1 class="text-3xl font-bold text-gray-800">Dashboard</h1>
    </div>

    <!-- Stats Cards -->
    <div v-if="stats" class="grid grid-cols-1 md:grid-cols-3 gap-4 mb-6">
      <Card>
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-600 text-sm mb-1">Total de Cobranças</p>
              <p class="text-3xl font-bold text-gray-800">{{ stats.totalCharges }}</p>
              <p class="text-lg text-gray-600 mt-1">{{ formatCurrency(stats.totalAmount) }}</p>
            </div>
            <i class="pi pi-chart-line text-4xl text-blue-500"></i>
          </div>
        </template>
      </Card>

      <Card>
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-600 text-sm mb-1">Cobranças Pagas</p>
              <p class="text-3xl font-bold text-green-600">{{ stats.paidCharges }}</p>
              <p class="text-lg text-gray-600 mt-1">{{ formatCurrency(stats.paidAmount) }}</p>
            </div>
            <i class="pi pi-check-circle text-4xl text-green-500"></i>
          </div>
        </template>
      </Card>

      <Card>
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-600 text-sm mb-1">Cobranças Pendentes</p>
              <p class="text-3xl font-bold text-orange-600">{{ stats.pendingCharges }}</p>
              <p class="text-lg text-gray-600 mt-1">{{ formatCurrency(stats.pendingAmount) }}</p>
            </div>
            <i class="pi pi-clock text-4xl text-orange-500"></i>
          </div>
        </template>
      </Card>
    </div>

    <!-- Recent Charges -->
    <Card>
      <template #header>
        <div class="flex justify-between items-center p-4">
          <h2 class="text-xl font-bold">Cobranças Recentes</h2>
          <Button 
            label="Ver Todas" 
            icon="pi pi-arrow-right"
            text
            @click="router.push('/charges')"
          />
        </div>
      </template>

      <template #content>
        <DataTable 
          v-if="recentCharges && recentCharges.length > 0"
          :value="recentCharges" 
          stripedRows
          :loading="loading"
        >
          <Column field="id" header="ID">
            <template #body="{ data }">
              <span class="font-mono text-sm">{{ data.id.substring(0, 8) }}...</span>
            </template>
          </Column>
          <Column field="name" header="Nome" />
          <Column field="amount" header="Valor">
            <template #body="{ data }">
              {{ formatCurrency(data.amount) }}
            </template>
          </Column>
          <Column field="status" header="Status">
            <template #body="{ data }">
              <Badge 
                :value="getStatusLabel(data.status)" 
                :severity="getStatusSeverity(data.status)"
              />
            </template>
          </Column>
          <Column field="createdAt" header="Criado em">
            <template #body="{ data }">
              {{ formatDate(data.createdAt) }}
            </template>
          </Column>
          <Column header="Ações">
            <template #body="{ data }">
              <Button 
                icon="pi pi-eye" 
                text 
                rounded
                severity="info"
                @click="router.push(`/charges/${data.id}`)"
              />
            </template>
          </Column>
        </DataTable>

        <div v-else-if="!loading" class="text-center py-8 text-gray-500">
          <i class="pi pi-inbox text-4xl mb-3 block"></i>
          <p>Nenhuma cobrança encontrada</p>
        </div>
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { DashboardStats, ChargeListItem } from '~/types/api'

definePageMeta({
  middleware: 'auth',
})

const api = useFastPixApi()
const router = useRouter()
const toast = useToast()

const stats = ref<DashboardStats | null>(null)
const recentCharges = ref<ChargeListItem[]>([])
const loading = ref(true)
const hasLoaded = ref(false) // Previne múltiplas cargas

const loadData = async () => {
  if (hasLoaded.value) return // Já carregou
  
  loading.value = true
  try {
    const [statsData, chargesData] = await Promise.all([
      api.getStats(),
      api.listCharges(1, 10),
    ])

    stats.value = statsData
    recentCharges.value = chargesData.items
    hasLoaded.value = true
  } catch (error: any) {
    console.error('Erro ao carregar dados:', error)
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: 'Não foi possível carregar os dados',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}

const formatCurrency = (value: number): string => {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  }).format(value)
}

const formatDate = (dateString: string): string => {
  return new Date(dateString).toLocaleString('pt-BR')
}

const getStatusLabel = (status: string): string => {
  const labels: Record<string, string> = {
    'PENDING': 'Pendente',
    'PAID': 'Pago',
    'EXPIRED': 'Expirado',
    'CANCELLED': 'Cancelado',
  }
  return labels[status] || status
}

const getStatusSeverity = (status: string): string => {
  const severities: Record<string, string> = {
    'PENDING': 'warning',
    'PAID': 'success',
    'EXPIRED': 'danger',
    'CANCELLED': 'secondary',
  }
  return severities[status] || 'info'
}

onMounted(() => {
  loadData()
})
</script>
