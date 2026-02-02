export interface TokenResponse {
  accessToken: string
  tokenType: string
  expiresIn: number
}

export interface LoginRequest {
  clientId: string
  clientSecret: string
}

export interface PixChargeRequest {
  name: string
  cpfCnpj: string
  amount: number
  email?: string
  mobilePhone?: string
  description?: string
  externalReference?: string
  dueDate?: string
}

export interface PixChargeResponse {
  paymentId: string
  status: string
  encodedImage: string
  payload: string
  expirationDate: string
}

export interface ChargeListItem {
  id: string
  name: string
  cpfCnpj: string
  amount: number
  status: string
  createdAt: string
  paidAt?: string
}

export interface ChargeListResponse {
  items: ChargeListItem[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface ChargeListItemApi {
  id: string
  asaasPaymentId?: string
  subscriberName?: string
  cpfCnpj?: string
  name?: string
  amount: number
  status: string
  dueDate?: string
  paidAt?: string | null
  createdAt: string
}

export interface ChargeListResponseApi {
  items: ChargeListItemApi[]
  totalCount: number
  page?: number
  pageSize?: number
  totalPages?: number
}

export interface ChargeDetailsResponse {
  id: string
  name: string
  cpfCnpj: string
  email?: string
  mobilePhone?: string
  amount: number
  description?: string
  externalReference?: string
  status: string
  encodedImage?: string
  payload?: string
  createdAt: string
  paidAt?: string
  expirationDate?: string
}

export interface DashboardStats {
  totalCharges: number
  totalAmount: number
  paidCharges: number
  paidAmount: number
  pendingCharges: number
  pendingAmount: number
}

export interface DashboardStatsApi {
  totalToday: number
  pendingCount: number
  receivedCount: number
  totalAmountToday: number
  totalAmountReceived: number
}

export interface OpenFinanceCapacityRequest {
  documentId: string
  claimedAmount: number
  currency?: string
  linkId?: string | null
  fromDate?: string | null
  toDate?: string | null
  reference?: string | null
}

export interface OpenFinanceCapacityResponse {
  decision: string
  isSufficient: boolean
  claimedAmount: number
  availableAmount: number
  currency: string
  rationale: string
  source: string
  checkedAt: string
  linkId?: string | null
}

export interface ApiClient {
  id: string
  name: string
  clientId: string
  isActive: boolean
  createdAt: string
  lastAccessAt?: string
}

export interface CreateApiClientRequest {
  name: string
  clientId: string
  clientSecret: string
  scopes?: string[]
}
