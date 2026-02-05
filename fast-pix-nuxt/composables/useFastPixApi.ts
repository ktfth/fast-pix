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

/**
 * Composable para interação com a API FastPix.
 * 
 * Fornece métodos para criar cobranças, listar, buscar detalhes,
 * estatísticas e validação de capacidade financeira via Open Finance.
 * Gerencia automaticamente autenticação e refresh de tokens.
 * 
 * @returns {Object} Métodos da API
 * @property {Function} createCharge - Cria uma nova cobrança PIX
 * @property {Function} listCharges - Lista cobranças com paginação e filtros
 * @property {Function} getCharge - Busca detalhes de uma cobrança específica
 * @property {Function} getStats - Obtém estatísticas do dashboard
 * @property {Function} validateOpenFinanceCapacity - Valida capacidade financeira
 * 
 * @example
 * ```typescript
 * const api = useFastPixApi()
 * 
 * // Criar cobrança
 * const charge = await api.createCharge({
 *   name: 'João Silva',
 *   cpfCnpj: '12345678900',
 *   email: 'joao@example.com',
 *   amount: 100.00,
 *   description: 'Pedido #123'
 * })
 * 
 * // Listar cobranças
 * const list = await api.listCharges(1, 20, 'PENDING')
 * ```
 */
export const useFastPixApi = () => {
  const authStore = useAuthStore()
  const config = useRuntimeConfig()

  /**
   * Realiza uma chamada à API com autenticação e tratamento de erros.
   * 
   * @template T Tipo da resposta esperada
   * @param {string} endpoint Endpoint da API (ex: '/api/charges/pix')
   * @param {Object} options Opções do $fetch
   * @returns {Promise<T>} Resposta tipada da API
   * @throws {Error} Erro HTTP ou de rede
   */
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

  /**
   * Cria uma nova cobrança PIX.
   * 
   * @param {PixChargeRequest} request Dados da cobrança (nome, CPF/CNPJ, valor, etc)
   * @returns {Promise<PixChargeResponse>} Cobrança criada com QR Code e payload PIX
   * @throws {Error} Erro de validação ou falha na API
   * 
   * @example
   * ```typescript
   * const charge = await createCharge({
   *   name: 'Maria Silva',
   *   cpfCnpj: '12345678900',
   *   email: 'maria@example.com',
   *   mobilePhone: '11999999999',
   *   amount: 50.00,
   *   description: 'Pagamento de serviço'
   * })
   * console.log(charge.pixQrCodePayload) // Copia e cola PIX
   * ```
   */
  const createCharge = async (request: PixChargeRequest): Promise<PixChargeResponse> => {
    return apiCall<PixChargeResponse>('/api/charges/pix', {
      method: 'POST',
      body: request,
    })
  }

  /**
   * Lista cobranças com paginação e filtros opcionais.
   * 
   * @param {number} page Página atual (default: 1)
   * @param {number} pageSize Tamanho da página (default: 20)
   * @param {string} [status] Filtro por status (PENDING, RECEIVED, OVERDUE, CANCELLED)
   * @param {string} [fromDate] Data inicial (ISO 8601)
   * @param {string} [toDate] Data final (ISO 8601)
   * @returns {Promise<ChargeListResponse>} Lista paginada de cobranças
   * 
   * @example
   * ```typescript
   * // Listar cobranças pendentes da página 1
   * const result = await listCharges(1, 20, 'PENDING')
   * console.log(result.items) // Array de cobranças
   * console.log(result.totalCount) // Total de registros
   * ```
   */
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

  /**
   * Busca detalhes completos de uma cobrança específica.
   * 
   * @param {string} id ID da cobrança (GUID)
   * @returns {Promise<ChargeDetailsResponse>} Detalhes da cobrança incluindo QR Code
   * @throws {Error} Erro 404 se cobrança não encontrada
   * 
   * @example
   * ```typescript
   * const charge = await getCharge('123e4567-e89b-12d3-a456-426614174000')
   * console.log(charge.status) // PENDING, RECEIVED, etc
   * console.log(charge.pixQrCodePayload) // Payload PIX
   * ```
   */
  const getCharge = async (id: string): Promise<ChargeDetailsResponse> => {
    return apiCall<ChargeDetailsResponse>(`/api/charges/${id}`)
  }

  /**
   * Obtém estatísticas do dashboard (cobranças do dia).
   * 
   * @returns {Promise<DashboardStats>} Estatísticas do dia atual
   * @property {number} totalCharges Total de cobranças criadas hoje
   * @property {number} totalAmount Valor total cobrado hoje
   * @property {number} paidCharges Total de cobranças pagas hoje
   * @property {number} paidAmount Valor total recebido hoje
   * @property {number} pendingCharges Total de cobranças pendentes
   * @property {number} pendingAmount Valor total pendente
   * 
   * @example
   * ```typescript
   * const stats = await getStats()
   * console.log(`Total hoje: R$ ${stats.totalAmount}`)
   * console.log(`Recebido: R$ ${stats.paidAmount}`)
   * console.log(`Pendente: ${stats.pendingCharges} cobranças`)
   * ```
   */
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

  /**
   * Valida capacidade financeira do usuário via Open Finance (Belvo).
   * 
   * @param {OpenFinanceCapacityRequest} request Dados para validação (CPF, valor)
   * @returns {Promise<OpenFinanceCapacityResponse>} Resultado da validação
   * @property {boolean} hasCapacity Indica se tem capacidade financeira
   * @property {string} reason Motivo caso não tenha capacidade
   * 
   * @example
   * ```typescript
   * const result = await validateOpenFinanceCapacity({
   *   cpf: '12345678900',
   *   requestedAmount: 1000.00
   * })
   * 
   * if (result.hasCapacity) {
   *   console.log('Cliente aprovado para o valor solicitado')
   * } else {
   *   console.log(`Não aprovado: ${result.reason}`)
   * }
   * ```
   */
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
