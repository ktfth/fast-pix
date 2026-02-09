# FastPix - Índice de Documentação para Agentes de IA

> Este arquivo fornece um índice estruturado de toda a documentação do projeto, otimizado para consumo por agentes de IA/código.

## 📚 Estrutura da Documentação

### Documentação Principal (Nível Raiz)

| Arquivo | Propósito | Público |
|---------|-----------|---------|
| [README.md](../README.md) | Visão geral do projeto, início rápido, arquitetura | Humanos (desenvolvedores) |
| [CONTEXT.md](../CONTEXT.md) | **Contexto completo do projeto para agentes de IA** | Agentes de IA/Código |
| [DOC_INDEX.md](./DOC_INDEX.md) | Este arquivo - navegação da documentação | Agentes de IA/Código |

### Documentação da API (docs/)

| Arquivo | Conteúdo | Tópicos Principais |
|---------|----------|-------------------|
| [index.md](./index.md) | Página inicial do MkDocs | Início rápido, navegação |
| [API.md](./API.md) | Referência completa da API | Endpoints, payloads, exemplos, autenticação |
| [USAGE.md](./USAGE.md) | Guia de uso | Ambientes, fluxos, exemplos |
| [ERROR_CODES.md](./ERROR_CODES.md) | Catálogo de erros | RFC 7807, tipos de erro, solução de problemas |
| [TESTING.md](./TESTING.md) | Guia de testes | SpecFlow, Newman, k6, execução de testes |
| [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | Especificação técnica | Arquitetura, infraestrutura, decisões de design |
| [PROVA_DE_LASTRO_SPEC.md](./PROVA_DE_LASTRO_SPEC.md) | **Especificação de Prova de Lastro** | Sistema de credenciais verificáveis para contextos de confiança |
| [TRACEABILITY.md](./TRACEABILITY.md) | Matriz de rastreabilidade | Trilha de auditoria, artefatos, conformidade |

### Documentação de Componentes

#### Backend (FastPixBff/)

| Localização | Tipo | Conteúdo |
|-------------|------|----------|
| `FastPixBff/README.md` | Guia | Configuração, setup, endpoints |
| `FastPixBff/docs/TECHNICAL_SPEC.md` | Especificação | Detalhes técnicos específicos do backend |
| `FastPixBff/docs/BENCHMARK.md` | Relatório | Benchmarks de performance, testes de carga |
| `FastPixBff/**/*.cs` | Código | Documentação XML em arquivos C# |

**Arquivos C# Principais com Documentação:**
- `Services/AsaasService.cs` - Integração com API Asaas
- `Services/ChargeService.cs` - Lógica de negócio de cobranças
- `Services/BelvoService.cs` - Integração Open Finance
- `Entities/*.cs` - Modelos de domínio
- `Models/*.cs` - DTOs e contratos

#### Frontend (fast-pix-nuxt/)

| Localização | Tipo | Conteúdo |
|-------------|------|----------|
| `fast-pix-nuxt/README.md` | Guia | Setup, arquitetura, páginas, solução de problemas |
| `fast-pix-nuxt/composables/*.ts` | Código | Documentação JSDoc em composables TypeScript |
| `fast-pix-nuxt/pages/*.vue` | Código | Componentes Vue com comentários inline |

**Arquivos TypeScript Principais com Documentação:**
- `composables/useAuth.ts` - Autenticação com Keycloak
- `composables/useFastPixApi.ts` - Cliente da API com auto-refresh
- `stores/auth.ts` - Gerenciamento de estado de autenticação
- `types/api.ts` - Definições de tipos TypeScript

#### Infraestrutura (infra/)

| Localização | Tipo | Conteúdo |
|-------------|------|----------|
| `infra/README.md` | Guia | Setup de infraestrutura, Docker, Kubernetes |
| `Tiltfile` | Configuração | Orquestração Tilt com comentários |
| `infra/dev/docker-compose.yml` | Configuração | Serviços do ambiente de desenvolvimento |

### Documentação de Processo (Auto Run Docs/)

| Arquivo | Conteúdo |
|---------|----------|
| `Initiation/Phase-01-Database-Foundation-And-Entities.md` | Fase de setup do banco de dados |
| `Initiation/Phase-02-Subscription-Services-And-Endpoints.md` | Implementação de serviços |
| `Initiation/Phase-03-Test-Project-Setup-And-Unit-Tests.md` | Infraestrutura de testes |
| `Initiation/Phase-04-SpecFlow-BDD-Tests.md` | Setup de testes BDD |
| `Initiation/Phase-05-Integration-Tests-And-Final-Validation.md` | Testes de integração |

### Documentação de Testes

| Localização | Tipo | Conteúdo |
|-------------|------|----------|
| `tests/load/fastpix.k6.js` | Script | Teste de carga k6 com comentários |
| `postman/FastPix.postman_collection.json` | Coleção | Testes de API Postman |
| `FastPixBff.Specs/Features/*.feature` | BDD | Cenários Gherkin |

## 🤖 Referência Rápida para Agentes de IA

### Entendendo o Projeto

**Comece aqui nesta ordem:**
1. [CONTEXT.md](../CONTEXT.md) - Visão geral completa, arquitetura, convenções
2. [README.md](../README.md) - Início rápido e funcionalidades de alto nível
3. [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) - Detalhes da arquitetura técnica
4. [API.md](./API.md) - Contratos da API e exemplos

### Fazendo Alterações no Código

**Antes de modificar código:**
1. Verifique [CONTEXT.md](../CONTEXT.md) para convenções de codificação
2. Revise a documentação de código existente (comentários XML/JSDoc)
3. Siga os padrões estabelecidos em arquivos similares
4. Atualize a documentação se mudar APIs públicas

**Backend (C#):**
- Adicione documentação XML a classes/métodos públicos
- Siga padrões async/await com CancellationToken
- Use ConfigureAwait(false) para código de biblioteca
- Adicione tratamento de exceções apropriado com AsaasException/BelvoException

**Frontend (TypeScript):**
- Adicione JSDoc a funções/composables exportados
- Use tipos TypeScript de `types/api.ts`
- Siga padrões da Composition API
- Mantenha estado reativo com stores Pinia

### Adicionando Funcionalidades

**Passos necessários:**
1. Atualize modelos de domínio em `Entities/` se necessário
2. Adicione métodos de serviço com documentação XML
3. Crie/atualize DTOs em `Models/`
4. Adicione endpoint da API com autenticação
5. Atualize API.md com novo endpoint
6. Adicione testes (SpecFlow, unitário ou integração)
7. Atualize CONTEXT.md se a arquitetura mudar

### Testes

**Ordem de execução de testes:**
1. Testes unitários: `dotnet test FastPixBff.Specs`
2. Testes de API: `newman run postman/FastPix.postman_collection.json`
3. Testes de carga: `k6 run tests/load/fastpix.k6.js`

**Localização dos testes BDD:** `FastPixBff.Specs/Features/*.feature`

### Decisões Arquiteturais

Padrões arquiteturais principais documentados em [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md):
- Padrão BFF (Backend for Frontend)
- Camada de serviço com injeção de dependência
- Padrão Repository com EF Core
- Autenticação JWT + Keycloak
- Observabilidade OpenTelemetry
- Circuit breaker para APIs externas

## 🔍 Encontrando Informações

### Por Tópico

| Tópico | Fonte Principal | Fontes Secundárias |
|--------|----------------|-------------------|
| **Endpoints da API** | [API.md](./API.md) | FastPixBff/Program.cs, Swagger |
| **Autenticação** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | FastPixBff/Auth/, useAuth.ts |
| **Schema do Banco de Dados** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | FastPixBff/Entities/, Migrations/ |
| **Tratamento de Erros** | [ERROR_CODES.md](./ERROR_CODES.md) | Exceções nas classes de serviço |
| **Performance** | FastPixBff/docs/BENCHMARK.md | TECHNICAL_SPEC.md |
| **Testes** | [TESTING.md](./TESTING.md) | FastPixBff.Specs/, tests/ |
| **Deploy** | infra/README.md | Tiltfile, docker-compose.yml |
| **Observabilidade** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | Program.cs setup OpenTelemetry |

### Por Tipo de Arquivo

**Contratos da API (Request/Response):**
- Backend: `FastPixBff/Models/*.cs`
- Frontend: `fast-pix-nuxt/types/api.ts`

**Lógica de Negócio:**
- Backend: `FastPixBff/Services/*.cs`
- Frontend: `fast-pix-nuxt/composables/*.ts`

**Acesso a Dados:**
- Context: `FastPixBff/Data/FastPixDbContext.cs`
- Entidades: `FastPixBff/Entities/*.cs`
- Migrations: `FastPixBff/Migrations/*.cs`

**Configuração:**
- Backend: `FastPixBff/appsettings.json`, `appsettings.Development.json`
- Frontend: `fast-pix-nuxt/.env`, `nuxt.config.ts`
- Infraestrutura: `Tiltfile`, `docker-compose.yml`

## 📋 Padrões de Documentação

### C# (Documentação XML)

```csharp
/// <summary>
/// Descrição breve do método/classe.
/// </summary>
/// <param name="paramName">Descrição do parâmetro.</param>
/// <returns>Descrição do valor de retorno.</returns>
/// <exception cref="ExceptionType">Quando esta exceção é lançada.</exception>
public async Task<Result> MethodAsync(string paramName, CancellationToken ct = default)
{
    // Implementação
}
```

### TypeScript (JSDoc)

```typescript
/**
 * Descrição breve da função/composable.
 * 
 * @param {ParamType} paramName - Descrição do parâmetro
 * @returns {ReturnType} Descrição do valor de retorno
 * 
 * @example
 * ```typescript
 * const result = myFunction('valor')
 * console.log(result)
 * ```
 */
export const myFunction = (paramName: ParamType): ReturnType => {
  // Implementação
}
```

### Markdown

- Use títulos hierárquicos (# ## ### ####)
- Inclua exemplos de código com syntax highlighting
- Use tabelas para dados estruturados
- Adicione diagramas quando útil (Mermaid, ASCII art)
- Links relativos para navegação entre documentos

## 🔄 Mantendo a Documentação Atualizada

Ao fazer alterações, atualize:

1. **Documentação de Código** - Sempre
   - Comentários XML/JSDoc para APIs públicas
   - Comentários inline para lógica complexa

2. **API.md** - Se a API mudar
   - Novos/modificados endpoints
   - Schemas de request/response alterados
   - Novos requisitos de autenticação

3. **CONTEXT.md** - Se a arquitetura mudar
   - Novos componentes ou serviços
   - Padrões ou convenções alterados
   - Stack tecnológico atualizado

4. **README.md** - Se funcionalidades de alto nível mudarem
   - Novas funcionalidades principais
   - Passos de início rápido alterados
   - Diagrama de arquitetura atualizado

5. **ERROR_CODES.md** - Se novos erros forem adicionados
   - Novos tipos de erro
   - Respostas de erro alteradas

## 📖 Referências Externas

- **API Asaas**: https://docs.asaas.com
- **API Belvo**: https://docs.belvo.com
- **ASP.NET Core**: https://docs.microsoft.com/aspnet/core
- **Nuxt**: https://nuxt.com/docs
- **Keycloak**: https://www.keycloak.org/documentation
- **OpenTelemetry**: https://opentelemetry.io/docs
- **SpecFlow**: https://docs.specflow.org
- **k6**: https://k6.io/docs

---

**Para Agentes de IA**: Este índice fornece um roteiro para toda a documentação do projeto. Comece com [CONTEXT.md](../CONTEXT.md) para entendimento completo do projeto, depois consulte documentos específicos conforme necessário para informações detalhadas.
