# Phase 03: Test Project Setup and Unit Tests

Esta fase cria o projeto de testes unitários com mocks do AsaasClient. Configuraremos xUnit, Moq e um banco de dados em memória para testes isolados. Os testes cobrem os serviços de negócio sem fazer chamadas reais à API do ASAAS.

## Tasks

- [ ] Criar projeto de testes unitários:
  - Executar `dotnet new xunit -n FastPixBff.Tests` na raiz do repositório
  - Adicionar referência ao projeto principal: `dotnet add FastPixBff.Tests reference FastPixBff`
  - Criar solution file se não existir: `dotnet new sln -n FastPixBff` e adicionar ambos projetos

- [ ] Adicionar pacotes de teste ao projeto FastPixBff.Tests:
  - Moq (para mocking)
  - Microsoft.EntityFrameworkCore.InMemory (para banco em memória)
  - FluentAssertions (para assertions expressivas)

- [ ] Criar helpers de teste em `FastPixBff.Tests/Helpers/`:
  - `TestDbContextFactory.cs` - Factory que cria FastPixDbContext com InMemory database
  - `AsaasClientMockBuilder.cs` - Builder fluent para configurar mocks do AsaasClient com respostas predefinidas

- [ ] Criar testes unitários para SubscriberService em `FastPixBff.Tests/Services/`:
  - `SubscriberServiceTests.cs` com casos:
    - CreateAsync_WithValidData_CreatesSubscriber
    - GetByCpfCnpjAsync_WhenExists_ReturnsSubscriber
    - GetByCpfCnpjAsync_WhenNotExists_ReturnsNull
    - UpdateAsync_WithExistingSubscriber_UpdatesData

- [ ] Criar testes unitários para ChargeService em `FastPixBff.Tests/Services/`:
  - `ChargeServiceTests.cs` com casos:
    - CreateAsync_WithValidData_CreatesCharge
    - GetActiveChargeForSubscriberAsync_WithRecentPayment_ReturnsCharge
    - GetActiveChargeForSubscriberAsync_WithExpiredPayment_ReturnsNull
    - UpdateStatusAsync_ToConfirmed_SetsPaidAt

- [ ] Criar testes unitários para SubscriptionService em `FastPixBff.Tests/Services/`:
  - `SubscriptionServiceTests.cs` com casos usando mock do AsaasClient:
    - CreatePixChargeAsync_WithNewSubscriber_CreatesCustomerAndPayment
    - CreatePixChargeAsync_WithExistingSubscriber_ReusesCustomerId
    - CheckSubscriptionStatusAsync_WithActiveSubscription_ReturnsIsActiveTrue
    - CheckSubscriptionStatusAsync_WithExpiredSubscription_ReturnsIsActiveFalse
    - ProcessPaymentWebhookAsync_PaymentConfirmed_UpdatesChargeStatus

- [ ] Executar todos os testes e verificar que passam:
  - Executar `dotnet test FastPixBff.Tests`
  - Todos os testes devem passar (verde)
  - Verificar cobertura básica dos cenários principais
