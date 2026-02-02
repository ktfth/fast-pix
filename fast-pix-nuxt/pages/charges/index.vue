<template>
  <div>
    <Breadcrumb :home="{ icon: 'pi pi-home', to: '/' }" :model="breadcrumbItems" class="mb-4" />

    <div class="flex justify-between items-center mb-6">
      <h1 class="text-3xl font-bold text-gray-800">Histórico de Cobranças</h1>
      <Button 
        label="Nova Cobrança" 
        icon="pi pi-plus"
        @click="router.push('/charges/create')"
      />
    </div>

    <Card>
      <template #content>
        <DataTable 
          :value="charges" 
          stripedRows
          paginator
          :rows="pageSize"
          :totalRecords="totalRecords"
          :loading="loading"
          @page="onPageChange"
          paginatorTemplate="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown"
          :rowsPerPageOptions="[10, 20, 50]"
        >
          <Column field="id" header="ID">
            <template #body="{ data }">
              <span class="font-mono text-sm">{{ data.id.substring(0, 8) }}...</span>
            </template>
          </Column>
          <Column field="name" header="Nome" sortable />
          <Column field="cpfCnpj" header="CPF/CNPJ">
            <template #body="{ data }">
              <span class="font-mono text-sm">{{ formatCpfCnpj(data.cpfCnpj) }}</span>
            </template>
          </Column>
          <Column field="amount" header="Valor" sortable>
            <template #body="{ data }">
              {{ formatCurrency(data.amount) }}
            </template>
          </Column>
          <Column field="status" header="Status" sortable>
            <template #body="{ data }">
              <Badge 
                :value="getStatusLabel(data.status)" 
                :severity="getStatusSeverity(data.status)"
              />
            </template>
          </Column>
          <Column field="createdAt" header="Criado em" sortable>
            <template #body="{ data }">
              {{ formatDate(data.createdAt) }}
            </template>
          </Column>
          <Column field="paidAt" header="Pago em">
            <template #body="{ data }">
              {{ data.paidAt ? formatDate(data.paidAt) : '-' }}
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
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { ChargeListItem } from '~/types/api'

definePageMeta({
  middleware: 'auth',
})

const api = useFastPixApi()
const router = useRouter()
const toast = useToast()

const breadcrumbItems = [
  { label: 'Histórico', to: '/charges' },
]

const charges = ref<ChargeListItem[]>([])
const loading = ref(true)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const loadCharges = async () => {
  loading.value = true
  try {
    const response = await api.listCharges(page.value, pageSize.value)
    charges.value = response.items
    totalRecords.value = response.totalCount
  } catch (error: any) {
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: 'Não foi possível carregar as cobranças',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}

const onPageChange = (event: any) => {
  page.value = event.page + 1
  pageSize.value = event.rows
  loadCharges()
}

const formatCurrency = (value: number): string => {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  }).format(value)
}

const formatCpfCnpj = (value?: string): string => {
  if (!value) return '-'
  if (value.length === 11) {
    return value.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4')
  } else if (value.length === 14) {
    return value.replace(/(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})/, '$1.$2.$3/$4-$5')
  }
  return value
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
  loadCharges()
})
</script>
