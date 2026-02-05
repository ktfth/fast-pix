import type { 
  PixChargeRequest,
  PixChargeResponse,
  ChargeListResponse,
  ChargeListResponseApi,
  ChargeDetailsResponse,
  DashboardStats,
  DashboardStatsApi,
  OpenFinanceCapacityRequest,
  OpenFinanceCapacityResponse,
} from '~/types/api'

export const useFastPixApi = () => {
  const authStore = useAuthStore()
  const config = useRuntimeConfig()

  const apiCall = async <T>(endpoint: string, options: any = {}): Promise<T> => {
    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
    }

    if (authStore.isReady) {
      await authStore.ensureFreshToken()
    }

    if (authStore.token) {
      headers['Authorization'] = `Bearer ${authStore.token}`
    }

    return await $fetch<T>(endpoint, {
      baseURL: config.public.apiBaseUrl,
      headers,
      retry: 1, // Reduzir retries para evitar lentidão
      timeout: 10000, // 10 segundos de timeout
      ...options,
    })
  }

  const createCharge = async (request: PixChargeRequest): Promise<PixChargeResponse> => {
    return apiCall<PixChargeResponse>('/api/charges/pix', {
      method: 'POST',
      body: request,
    })
  }

  const listCharges = async (
    page: number = 1,
    pageSize: number = 20,
    status?: string,
    fromDate?: string,
    toDate?: string
  ): Promise<ChargeListResponse> => {
    const params = new URLSearchParams({
      page: page.toString(),
      pageSize: pageSize.toString(),
    })

    if (status) params.append('status', status)
    if (fromDate) params.append('fromDate', fromDate)
    if (toDate) params.append('toDate', toDate)

    const response = await apiCall<ChargeListResponseApi>(`/api/charges/list?${params.toString()}`)

    return {
      items: response.items.map((item) => ({
        id: item.id,
        name: item.name ?? item.subscriberName ?? '',
        cpfCnpj: item.cpfCnpj ?? '',
        amount: item.amount,
        status: item.status,
        createdAt: item.createdAt,
        paidAt: item.paidAt ?? undefined,
      })),
      totalCount: response.totalCount,
      page: response.page ?? page,
      pageSize: response.pageSize ?? pageSize,
      totalPages: response.totalPages ?? Math.ceil(response.totalCount / pageSize),
    }
  }

  const getCharge = async (id: string): Promise<ChargeDetailsResponse> => {
    return apiCall<ChargeDetailsResponse>(`/api/charges/${id}`)
  }

  const getStats = async (): Promise<DashboardStats> => {
    const apiStats = await apiCall<DashboardStatsApi>('/api/charges/stats')
    const toNumber = (value: unknown): number => {
      if (typeof value === 'number') return Number.isFinite(value) ? value : 0
      if (typeof value === 'string') {
        const parsed = Number(value)
        return Number.isFinite(parsed) ? parsed : 0
      }
      return 0
    }

    const totalAmount = toNumber(apiStats.totalAmountToday)
    const paidAmount = toNumber(apiStats.totalAmountReceived)

    return {
      totalCharges: toNumber(apiStats.totalToday),
      totalAmount,
      paidCharges: toNumber(apiStats.receivedCount),
      paidAmount,
      pendingCharges: toNumber(apiStats.pendingCount),
      pendingAmount: Math.max(totalAmount - paidAmount, 0),
    }
  }

  const validateOpenFinanceCapacity = async (
    request: OpenFinanceCapacityRequest
  ): Promise<OpenFinanceCapacityResponse> => {
    return apiCall<OpenFinanceCapacityResponse>('/api/open-finance/validate-capacity', {
      method: 'POST',
      body: request,
    })
  }

  return {
    createCharge,
    listCharges,
    getCharge,
    getStats,
    validateOpenFinanceCapacity,
  }
}
