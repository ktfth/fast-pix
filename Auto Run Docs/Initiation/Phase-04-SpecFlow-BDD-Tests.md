# Phase 04: SpecFlow BDD Tests

Esta fase implementa testes BDD (Behavior Driven Development) usando SpecFlow. Os cenários em Gherkin descrevem o comportamento do sistema de assinaturas em linguagem natural, facilitando comunicação com stakeholders. Todos os testes usam mocks, sem chamadas reais ao ASAAS.

## Tasks

- [ ] Adicionar pacotes SpecFlow ao projeto FastPixBff.Tests:
  - SpecFlow.xUnit
  - SpecFlow.Tools.MsBuild.Generation

- [ ] Criar pasta Features e arquivo de configuração:
  - Criar `FastPixBff.Tests/Features/` para arquivos .feature
  - Criar `specflow.json` na raiz do projeto de testes com configuração básica de idioma (pt-BR)

- [ ] Criar feature de criação de cobrança PIX em `FastPixBff.Tests/Features/`:
  - `CriarCobrancaPix.feature` com cenários em português:
    - Cenário: Criar cobrança PIX para novo assinante
    - Cenário: Criar cobrança PIX para assinante existente
    - Cenário: Falha ao criar cobrança sem CPF/CNPJ
    - Cenário: Falha ao criar cobrança com valor zero

- [ ] Criar feature de verificação de assinatura em `FastPixBff.Tests/Features/`:
  - `VerificarAssinatura.feature` com cenários:
    - Cenário: Assinatura ativa com pagamento recente
    - Cenário: Assinatura expirada após 30 dias
    - Cenário: Assinatura inexistente para CPF não cadastrado

- [ ] Criar feature de processamento de webhook em `FastPixBff.Tests/Features/`:
  - `ProcessarWebhook.feature` com cenários:
    - Cenário: Confirmar pagamento via webhook
    - Cenário: Marcar pagamento como atrasado
    - Cenário: Rejeitar webhook com token inválido

- [ ] Criar Steps de contexto compartilhado em `FastPixBff.Tests/Steps/`:
  - `SharedContext.cs` - classe para compartilhar estado entre steps (DbContext, mocks, respostas)
  - Registrar como [Binding] com setup de DbContext InMemory e AsaasClient mockado

- [ ] Criar Step Definitions para CriarCobrancaPix em `FastPixBff.Tests/Steps/`:
  - `CriarCobrancaPixSteps.cs` implementando Given/When/Then
  - Given: configura dados do assinante e mock do Asaas
  - When: executa CreatePixChargeAsync
  - Then: verifica resposta e dados persistidos

- [ ] Criar Step Definitions para VerificarAssinatura em `FastPixBff.Tests/Steps/`:
  - `VerificarAssinaturaSteps.cs` implementando Given/When/Then
  - Given: configura assinante e cobranças no banco (com datas específicas)
  - When: executa CheckSubscriptionStatusAsync
  - Then: verifica IsActive, DaysRemaining, etc.

- [ ] Criar Step Definitions para ProcessarWebhook em `FastPixBff.Tests/Steps/`:
  - `ProcessarWebhookSteps.cs` implementando Given/When/Then
  - Given: configura cobrança pendente no banco
  - When: processa evento de webhook
  - Then: verifica status atualizado da cobrança

- [ ] Executar todos os testes SpecFlow e verificar que passam:
  - Executar `dotnet test FastPixBff.Tests --filter Category=SpecFlow` ou simplesmente `dotnet test`
  - Todos os cenários BDD devem passar
  - Revisar output para garantir que cenários estão sendo executados
