# Phase 05: Integration Tests and Final Validation

Esta fase finaliza o projeto com testes de integração dos endpoints HTTP usando WebApplicationFactory e mocks. Validamos o fluxo completo end-to-end (request HTTP -> serviço -> banco -> response) sem depender do ASAAS real. Também garantimos que todas as migrações e testes passam.

## Tasks

- [ ] Adicionar pacote de testes de integração ao FastPixBff.Tests:
  - Microsoft.AspNetCore.Mvc.Testing

- [ ] Criar Custom WebApplicationFactory em `FastPixBff.Tests/Integration/`:
  - `CustomWebApplicationFactory.cs` que:
    - Substitui DbContext por InMemory database
    - Substitui AsaasClient por mock configurável
    - Expõe métodos para configurar respostas do mock Asaas

- [ ] Criar testes de integração para endpoint de cobrança PIX em `FastPixBff.Tests/Integration/`:
  - `PixChargeEndpointTests.cs` com casos:
    - POST_CreatePixCharge_ReturnsOkWithPixData
    - POST_CreatePixCharge_WithInvalidData_ReturnsBadRequest
    - GET_GetCharge_ReturnsChargeDetails
    - GET_GetCharge_WithInvalidId_ReturnsNotFound (ou erro apropriado)

- [ ] Criar testes de integração para endpoint de status de assinatura em `FastPixBff.Tests/Integration/`:
  - `SubscriptionStatusEndpointTests.cs` com casos:
    - GET_SubscriptionStatus_WithActiveSubscription_ReturnsActive
    - GET_SubscriptionStatus_WithExpiredSubscription_ReturnsInactive
    - GET_SubscriptionStatus_WithUnknownCpf_ReturnsNotFound

- [ ] Criar testes de integração para webhook em `FastPixBff.Tests/Integration/`:
  - `WebhookEndpointTests.cs` com casos:
    - POST_Webhook_PaymentConfirmed_UpdatesDatabase
    - POST_Webhook_WithInvalidToken_ReturnsUnauthorized
    - POST_Webhook_WithInvalidPayload_ReturnsBadRequest

- [ ] Criar teste de integração para health check em `FastPixBff.Tests/Integration/`:
  - `HealthEndpointTests.cs` verificando:
    - GET_Health_ReturnsOkWithDatabaseStatus

- [ ] Executar suite completa de testes e gerar relatório:
  - Executar `dotnet test FastPixBff.Tests --logger "console;verbosity=detailed"`
  - Verificar que todos os testes (unitários, BDD e integração) passam
  - Gerar relatório com `dotnet test FastPixBff.Tests --collect:"XPlat Code Coverage"` se disponível

- [ ] Validação final do projeto:
  - Executar `dotnet build` na solução completa
  - Verificar que não há warnings críticos
  - Executar `dotnet ef migrations script --project FastPixBff` para confirmar migrações válidas
  - Documentar no console os endpoints disponíveis e como testar manualmente
