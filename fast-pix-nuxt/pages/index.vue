<template>
  <div>
    <section class="mb-10 rounded-3xl border border-white/60 bg-white/80 p-8 shadow-xl backdrop-blur">
      <div class="flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
        <div>
          <p class="text-xs uppercase tracking-[0.3em] text-slate-500">Visao geral</p>
          <h1 class="text-4xl font-semibold text-slate-900">Dashboard FastPix</h1>
          <p class="mt-2 text-slate-600">
            Acompanhe cobrancas Pix em tempo real com autenticacao Keycloak e roteamento seguro pelo Kong.
          </p>
        </div>
        <div class="flex items-center gap-3 rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-600">
          <i class="pi pi-shield text-sky-600"></i>
          Sessao ativa via Keycloak
        </div>
      </div>
    </section>

    <div v-if="stats" class="grid grid-cols-1 gap-4 lg:grid-cols-3">
      <Card class="stats-card">
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-sm text-slate-500">Total de Cobrancas</p>
              <p class="text-3xl font-semibold text-slate-900">{{ stats.totalCharges }}</p>
              <p class="text-lg text-slate-500 mt-1">{{ formatCurrency(stats.totalAmount) }}</p>
            </div>
            <div class="flex h-14 w-14 items-center justify-center rounded-2xl bg-sky-500/10 text-sky-600">
              <i class="pi pi-chart-line text-3xl"></i>
            </div>
          </div>
        </template>
      </Card>

      <Card class="stats-card">
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-sm text-slate-500">Cobrancas Pagas</p>
              <p class="text-3xl font-semibold text-emerald-600">{{ stats.paidCharges }}</p>
              <p class="text-lg text-slate-500 mt-1">{{ formatCurrency(stats.paidAmount) }}</p>
            </div>
            <div class="flex h-14 w-14 items-center justify-center rounded-2xl bg-emerald-500/10 text-emerald-600">
              <i class="pi pi-check-circle text-3xl"></i>
            </div>
          </div>
        </template>
      </Card>

      <Card class="stats-card">
        <template #content>
          <div class="flex items-center justify-between">
            <div>
              <p class="text-sm text-slate-500">Cobrancas Pendentes</p>
              <p class="text-3xl font-semibold text-amber-500">{{ stats.pendingCharges }}</p>
              <p class="text-lg text-slate-500 mt-1">{{ formatCurrency(stats.pendingAmount) }}</p>
            </div>
            <div class="flex h-14 w-14 items-center justify-center rounded-2xl bg-amber-500/10 text-amber-500">
              <i class="pi pi-clock text-3xl"></i>
            </div>
          </div>
        </template>
      </Card>
    </div>

    <Card class="mt-8">
      <template #header>
        <div class="flex flex-wrap items-center justify-between gap-3 p-4">
          <div>
            <h2 class="text-xl font-semibold">Cobrancas Recentes</h2>
            <p class="text-sm text-slate-500">Ultimas movimentacoes no FastPix</p>
          </div>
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
          <Column header="Acoes">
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

        <div v-else-if="!loading" class="text-center py-10 text-slate-500">
          <i class="pi pi-inbox text-4xl mb-3 block"></i>
          <p>Nenhuma cobranca encontrada</p>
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
const hasLoaded = ref(false)

const loadData = async () => {
  if (hasLoaded.value) return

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
      detail: 'Nao foi possivel carregar os dados',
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
    PENDING: 'Pendente',
    PAID: 'Pago',
    EXPIRED: 'Expirado',
    CANCELLED: 'Cancelado',
  }
  return labels[status] || status
}

const getStatusSeverity = (status: string): string => {
  const severities: Record<string, string> = {
    PENDING: 'warning',
    PAID: 'success',
    EXPIRED: 'danger',
    CANCELLED: 'secondary',
  }
  return severities[status] || 'info'
}

onMounted(() => {
  loadData()
})
</script>
