<template>
  <div>
    <Breadcrumb :home="{ icon: 'pi pi-home', to: '/' }" :model="breadcrumbItems" class="mb-4" />

    <h1 class="text-3xl font-bold text-gray-800 mb-6">Nova Cobrança PIX</h1>

    <Card v-if="!chargeResult">
      <template #content>
        <form @submit.prevent="handleSubmit" class="space-y-6">
          <!-- Dados do Cliente -->
          <div>
            <h3 class="text-xl font-semibold mb-4">Dados do Cliente</h3>
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div class="flex flex-col gap-2">
                <label for="name" class="font-semibold">Nome Completo *</label>
                <InputText 
                  id="name"
                  v-model="form.name"
                  placeholder="Nome do cliente"
                  :class="{ 'p-invalid': errors.name }"
                />
                <small v-if="errors.name" class="p-error">{{ errors.name }}</small>
              </div>

              <div class="flex flex-col gap-2">
                <label for="cpfCnpj" class="font-semibold">CPF/CNPJ *</label>
                <InputText 
                  id="cpfCnpj"
                  v-model="form.cpfCnpj"
                  placeholder="000.000.000-00"
                  :class="{ 'p-invalid': errors.cpfCnpj }"
                />
                <small v-if="errors.cpfCnpj" class="p-error">{{ errors.cpfCnpj }}</small>
              </div>

              <div class="flex flex-col gap-2">
                <label for="email" class="font-semibold">Email</label>
                <InputText 
                  id="email"
                  v-model="form.email"
                  type="email"
                  placeholder="email@exemplo.com"
                />
              </div>

              <div class="flex flex-col gap-2">
                <label for="mobilePhone" class="font-semibold">Telefone</label>
                <InputText 
                  id="mobilePhone"
                  v-model="form.mobilePhone"
                  placeholder="(11) 99999-9999"
                />
              </div>
            </div>
          </div>

          <!-- Dados da Cobrança -->
          <div>
            <h3 class="text-xl font-semibold mb-4">Dados da Cobrança</h3>
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div class="flex flex-col gap-2">
                <label for="amount" class="font-semibold">Valor *</label>
                <InputNumber 
                  id="amount"
                  v-model="form.amount"
                  mode="currency"
                  currency="BRL"
                  locale="pt-BR"
                  :min="0"
                  :class="{ 'p-invalid': errors.amount }"
                />
                <small v-if="errors.amount" class="p-error">{{ errors.amount }}</small>
              </div>

              <div class="flex flex-col gap-2">
                <label for="dueDate" class="font-semibold">Data de Vencimento</label>
                <DatePicker 
                  id="dueDate"
                  v-model="form.dueDate"
                  dateFormat="dd/mm/yy"
                  :minDate="new Date()"
                  showIcon
                />
              </div>

              <div class="flex flex-col gap-2 md:col-span-2">
                <label for="description" class="font-semibold">Descrição</label>
                <Textarea 
                  id="description"
                  v-model="form.description"
                  rows="3"
                  placeholder="Descrição da cobrança"
                />
              </div>

              <div class="flex flex-col gap-2 md:col-span-2">
                <label for="externalReference" class="font-semibold">Referência Externa</label>
                <InputText 
                  id="externalReference"
                  v-model="form.externalReference"
                  placeholder="ID do seu sistema"
                />
              </div>
            </div>
          </div>

          <div class="flex gap-3">
            <Button 
              type="submit" 
              label="Criar Cobrança" 
              icon="pi pi-check"
              :loading="loading"
            />
            <Button 
              type="button"
              label="Cancelar" 
              icon="pi pi-times"
              severity="secondary"
              outlined
              @click="router.push('/')"
            />
          </div>
        </form>
      </template>
    </Card>

    <!-- Resultado da Cobrança -->
    <Card v-else>
      <template #content>
        <div class="text-center space-y-4">
          <div class="bg-green-50 border border-green-200 rounded p-4">
            <i class="pi pi-check-circle text-4xl text-green-600 mb-2"></i>
            <p class="text-xl font-semibold text-green-800">Cobrança criada com sucesso!</p>
          </div>

          <div class="bg-white border rounded p-4">
            <img :src="chargeResult.encodedImage" alt="QR Code" class="mx-auto mb-4" />
            <div class="font-mono text-xs bg-gray-100 p-3 rounded break-all">
              {{ chargeResult.payload }}
            </div>
            <p class="text-sm text-gray-600 mt-2">
              Expira em: {{ formatDate(chargeResult.expirationDate) }}
            </p>
          </div>

          <div class="flex gap-3 justify-center">
            <Button 
              label="Criar Nova Cobrança" 
              icon="pi pi-plus"
              @click="resetForm"
            />
            <Button 
              label="Ver Detalhes" 
              icon="pi pi-eye"
              severity="secondary"
              outlined
              @click="router.push(`/charges/${chargeResult.paymentId}`)"
            />
          </div>
        </div>
      </template>
    </Card>
  </div>
</template>

<script setup lang="ts">
import { useToast } from 'primevue/usetoast'
import type { PixChargeRequest, PixChargeResponse } from '~/types/api'

definePageMeta({
  middleware: 'auth',
})

const api = useFastPixApi()
const router = useRouter()
const toast = useToast()

const breadcrumbItems = [
  { label: 'Nova Cobrança', to: '/charges/create' },
]

const form = ref({
  name: '',
  cpfCnpj: '',
  email: '',
  mobilePhone: '',
  amount: 0,
  description: '',
  externalReference: '',
  dueDate: null as Date | null,
})

const errors = ref({
  name: '',
  cpfCnpj: '',
  amount: '',
})

const loading = ref(false)
const chargeResult = ref<PixChargeResponse | null>(null)

const validate = (): boolean => {
  errors.value = { name: '', cpfCnpj: '', amount: '' }
  let isValid = true

  if (!form.value.name.trim()) {
    errors.value.name = 'Nome é obrigatório'
    isValid = false
  }

  if (!form.value.cpfCnpj.trim()) {
    errors.value.cpfCnpj = 'CPF/CNPJ é obrigatório'
    isValid = false
  }

  if (!form.value.amount || form.value.amount <= 0) {
    errors.value.amount = 'Valor deve ser maior que zero'
    isValid = false
  }

  return isValid
}

const cleanCpfCnpj = (value: string): string => {
  return value.replace(/\D/g, '')
}

const cleanPhone = (value: string): string => {
  return value.replace(/\D/g, '')
}

const handleSubmit = async () => {
  if (!validate()) return

  loading.value = true

  try {
    const request: PixChargeRequest = {
      name: form.value.name.trim(),
      cpfCnpj: cleanCpfCnpj(form.value.cpfCnpj),
      amount: form.value.amount,
      email: form.value.email.trim() || undefined,
      mobilePhone: form.value.mobilePhone ? cleanPhone(form.value.mobilePhone) : undefined,
      description: form.value.description.trim() || undefined,
      externalReference: form.value.externalReference.trim() || undefined,
      dueDate: form.value.dueDate ? form.value.dueDate.toISOString().split('T')[0] : undefined,
    }

    chargeResult.value = await api.createCharge(request)

    toast.add({
      severity: 'success',
      summary: 'Sucesso',
      detail: 'Cobrança criada com sucesso!',
      life: 3000,
    })
  } catch (error: any) {
    toast.add({
      severity: 'error',
      summary: 'Erro',
      detail: error.message || 'Erro ao criar cobrança',
      life: 3000,
    })
  } finally {
    loading.value = false
  }
}

const resetForm = () => {
  form.value = {
    name: '',
    cpfCnpj: '',
    email: '',
    mobilePhone: '',
    amount: 0,
    description: '',
    externalReference: '',
    dueDate: null,
  }
  chargeResult.value = null
}

const formatDate = (dateString: string): string => {
  return new Date(dateString).toLocaleString('pt-BR')
}
</script>
