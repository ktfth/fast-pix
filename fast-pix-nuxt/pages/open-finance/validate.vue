<template>
  <div>
    <Breadcrumb :home="{ icon: 'pi pi-home', to: '/' }" :model="breadcrumbItems" class="mb-4" />

    <div class="flex justify-between items-center mb-6">
      <h1 class="text-3xl font-bold text-gray-800">Validar Capacidade (Open Finance)</h1>
    </div>

    <Card class="mb-6">
      <template #content>
        <form @submit.prevent="handleValidate" class="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div class="flex flex-col gap-2">
            <label for="documentId" class="font-semibold">CPF/CNPJ</label>
            <InputText
              id="documentId"
              v-model="form.documentId"
              placeholder="Somente números"
              :class="{ 'p-invalid': errors.documentId }"
            />
            <small v-if="errors.documentId" class="p-error">{{ errors.documentId }}</small>
          </div>

          <div class="flex flex-col gap-2">
            <label for="claimedAmount" class="font-semibold">Valor Declarado</label>
            <InputNumber
              id="claimedAmount"
              v-model="form.claimedAmount"
              mode="currency"
              currency="BRL"
              locale="pt-BR"
              :class="{ 'p-invalid': errors.claimedAmount }"
            />
            <small v-if="errors.claimedAmount" class="p-error">{{ errors.claimedAmount }}</small>
          </div>

          <div class="flex flex-col gap-2">
            <label for="linkId" class="font-semibold">Link ID (Belvo)</label>
            <InputText
              id="linkId"
              v-model="form.linkId"
              placeholder="Obrigatório quando Belvo mock = false"
            />
          </div>

          <div class="flex flex-col gap-2">
            <label for="reference" class="font-semibold">Referência</label>
            <InputText
              id="reference"
              v-model="form.reference"
              placeholder="Ex: proposta-0001"
            />
          </div>

          <div class="flex flex-col gap-2">
            <label for="fromDate" class="font-semibold">Data inicial</label>
            <DatePicker
              id="fromDate"
              v-model="form.fromDate"
              dateFormat="yy-mm-dd"
              showIcon
            />
          </div>

          <div class="flex flex-col gap-2">
            <label for="toDate" class="font-semibold">Data final</label>
            <DatePicker
              id="toDate"
              v-model="form.toDate"
              dateFormat="yy-mm-dd"
              showIcon
            />
          </div>

          <div class="md:col-span-2 flex justify-end gap-2 mt-2">
            <Button
              type="button"
              label="Limpar"
              icon="pi pi-times"
              text
              @click="resetForm"
            />
            <Button
              type="submit"
              label="Validar"
              icon="pi pi-check"
              :loading="loading"
              severity="primary"
            />
          </div>
        </form>
      </template>
    </Card>

    <Card v-if="result">
      <template #content>
        <div class="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
          <div>
            <p class="text-sm text-gray-600 mb-1">Decisão</p>
            <div class="flex items-center gap-2">
              <Badge :value="result.decision" :severity="decisionSeverity" />
              <span class="text-sm text-gray-500">{{ result.rationale }}</span>
            </div>
          </div>
          <div class="text-right">
            <p class="text-sm text-gray-600">Valor declarado</p>
            <p class="text-2xl font-bold text-gray-800">{{ formatCurrency(result.claimedAmount) }}</p>
          </div>
          <div class="text-right">
            <p class="text-sm text-gray-600">Saldo agregado</p>
            <p class="text-2xl font-bold text-gray-800">{{ formatCurrency(result.availableAmount) }}</p>
          </div>
        </div>

        <div class="mt-4 text-sm text-gray-600">
          <p><strong>Fonte:</strong> {{ result.source }}</p>
          <p><strong>Verificado em:</strong> {{ formatDateTime(result.checkedAt) }}</p>
          <p v-if="result.linkId"><strong>Link ID:</strong> {{ result.linkId }}</p>
        </div>
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { OpenFinanceCapacityResponse } from '~/types/api'

definePageMeta({
  middleware: 'auth',
})

const api = useFastPixApi()
const toast = useToast()

const breadcrumbItems = [
  { label: 'Open Finance', to: '/open-finance/validate' },
]

const loading = ref(false)
const result = ref<OpenFinanceCapacityResponse | null>(null)

const form = ref({
  documentId: '',
  claimedAmount: null as number | null,
  linkId: '',
  reference: '',
  fromDate: null as Date | null,
  toDate: null as Date | null,
})

const errors = ref({
  documentId: '',
  claimedAmount: '',
})

const decisionSeverity = computed(() => {
  if (!result.value) return 'info'
  return result.value.isSufficient ? 'success' : 'danger'
})

const validateForm = () => {
  errors.value = { documentId: '', claimedAmount: '' }
  let isValid = true

  if (!form.value.documentId) {
    errors.value.documentId = 'CPF/CNPJ é obrigatório'
    isValid = false
  }

  if (!form.value.claimedAmount || form.value.claimedAmount <= 0) {
    errors.value.claimedAmount = 'Valor declarado deve ser maior que zero'
    isValid = false
  }

  return isValid
}

const toIsoDate = (value: Date | null): string | null => {
  if (!value) return null
  return value.toISOString().slice(0, 10)
}

const handleValidate = async () => {
  if (!validateForm()) return
  loading.value = true
  result.value = null

  try {
    const response = await api.validateOpenFinanceCapacity({
      documentId: form.value.documentId,
      claimedAmount: form.value.claimedAmount ?? 0,
      currency: 'BRL',
      linkId: form.value.linkId || null,
      reference: form.value.reference || null,
      fromDate: toIsoDate(form.value.fromDate),
      toDate: toIsoDate(form.value.toDate),
    })

    result.value = response
    toast.add({
      severity: response.isSufficient ? 'success' : 'warn',
      summary: 'Validação concluída',
      detail: response.rationale,
      life: 3000,
    })
  } catch (error: any) {
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: error?.message || 'Não foi possível validar a capacidade',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}

const resetForm = () => {
  form.value = {
    documentId: '',
    claimedAmount: null,
    linkId: '',
    reference: '',
    fromDate: null,
    toDate: null,
  }
  errors.value = { documentId: '', claimedAmount: '' }
  result.value = null
}

const formatCurrency = (value: number): string => {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  }).format(value)
}

const formatDateTime = (value: string): string => {
  return new Date(value).toLocaleString('pt-BR')
}
</script>
