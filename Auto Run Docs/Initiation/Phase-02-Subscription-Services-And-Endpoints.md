# Phase 02: Subscription Services and Endpoints

Esta fase implementa a lógica de negócio central do sistema de assinaturas. Criaremos os serviços que gerenciam assinantes e cobranças, incluindo a lógica de verificação de assinatura ativa (período de 1 mês). Novos endpoints permitirão criar assinantes, verificar status de assinatura e processar pagamentos via webhook.

## Tasks

- [ ] Criar interface e serviço de assinantes em `FastPixBff/Services/`:
  - `ISubscriberService.cs` com métodos: GetByIdAsync, GetByCpfCnpjAsync, CreateAsync, UpdateAsync
  - `SubscriberService.cs` implementando a interface usando FastPixDbContext
  - Registrar ISubscriberService no Program.cs com AddScoped

- [ ] Criar interface e serviço de cobranças em `FastPixBff/Services/`:
  - `IChargeService.cs` com métodos: GetByIdAsync, GetByAsaasPaymentIdAsync, CreateAsync, UpdateStatusAsync, GetActiveChargeForSubscriberAsync
  - `ChargeService.cs` implementando a interface
  - Método GetActiveChargeForSubscriberAsync deve retornar cobrança com Status=Confirmed/Received e PaidAt nos últimos 30 dias
  - Registrar IChargeService no Program.cs com AddScoped

- [ ] Criar serviço de assinatura (orquestrador) em `FastPixBff/Services/`:
  - `ISubscriptionService.cs` com métodos: CreatePixChargeAsync, CheckSubscriptionStatusAsync, ProcessPaymentWebhookAsync
  - `SubscriptionService.cs` que orquestra AsaasClient, SubscriberService e ChargeService
  - CreatePixChargeAsync: cria/atualiza subscriber, cria payment no Asaas, salva charge no banco
  - CheckSubscriptionStatusAsync: verifica se subscriber tem cobrança paga válida (últimos 30 dias)
  - ProcessPaymentWebhookAsync: atualiza status da charge baseado no evento do webhook
  - Registrar ISubscriptionService no Program.cs

- [ ] Refatorar endpoint POST /api/charges/pix para usar SubscriptionService:
  - Injetar ISubscriptionService ao invés de usar AsaasClient diretamente
  - Chamar CreatePixChargeAsync passando PixChargeRequest
  - Manter mesma estrutura de resposta PixChargeResponse
  - Remover lógica duplicada do endpoint (mover para serviço)

- [ ] Criar endpoint GET /api/subscriptions/{cpfCnpj}/status:
  - Receber CPF/CNPJ como parâmetro de rota
  - Chamar CheckSubscriptionStatusAsync do SubscriptionService
  - Retornar SubscriptionStatusResponse com: IsActive, SubscriberName, LastPaymentDate, ExpiresAt, DaysRemaining

- [ ] Refatorar endpoint POST /webhooks/asaas para processar pagamentos:
  - Chamar ProcessPaymentWebhookAsync do SubscriptionService
  - Mapear eventos PAYMENT_CONFIRMED, PAYMENT_RECEIVED para atualizar Charge.Status e PaidAt
  - Mapear eventos PAYMENT_OVERDUE, PAYMENT_REFUNDED para atualizar status correspondente
  - Manter validação de webhook token existente

- [ ] Criar DTOs de resposta em `FastPixBff/Models/`:
  - `SubscriptionStatusResponse.cs` com IsActive, SubscriberName, LastPaymentDate, ExpiresAt, DaysRemaining

- [ ] Testar manualmente os endpoints (build e run):
  - Compilar projeto com `dotnet build FastPixBff`
  - Iniciar API e verificar Swagger disponível
  - Confirmar que endpoints aparecem na documentação
