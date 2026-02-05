# FastPix - Documentation Index for AI Agents

> This file provides a structured index of all documentation in the project, optimized for AI/code agent consumption.

## 📚 Documentation Structure

### Core Documentation (Root Level)

| File | Purpose | Audience |
|------|---------|----------|
| [README.md](../README.md) | Project overview, quick start, architecture | Humans (developers) |
| [CONTEXT.md](../CONTEXT.md) | **Complete project context for AI agents** | AI/Code Agents |
| [DOC_INDEX.md](./DOC_INDEX.md) | This file - documentation navigation | AI/Code Agents |

### API Documentation (docs/)

| File | Content | Key Topics |
|------|---------|------------|
| [index.md](./index.md) | MkDocs homepage | Quick start, navigation |
| [API.md](./API.md) | Complete API reference | Endpoints, payloads, examples, authentication |
| [USAGE.md](./USAGE.md) | Usage guide | Environments, flows, examples |
| [ERROR_CODES.md](./ERROR_CODES.md) | Error catalog | RFC 7807, error types, troubleshooting |
| [TESTING.md](./TESTING.md) | Testing guide | SpecFlow, Newman, k6, test execution |
| [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | Technical specification | Architecture, infrastructure, design decisions |
| [TRACEABILITY.md](./TRACEABILITY.md) | Traceability matrix | Audit trail, artifacts, compliance |

### Component Documentation

#### Backend (FastPixBff/)

| Location | Type | Content |
|----------|------|---------|
| `FastPixBff/README.md` | Guide | Configuration, setup, endpoints |
| `FastPixBff/docs/TECHNICAL_SPEC.md` | Spec | Backend-specific technical details |
| `FastPixBff/docs/BENCHMARK.md` | Report | Performance benchmarks, load tests |
| `FastPixBff/**/*.cs` | Code | XML documentation in C# files |

**Key C# Files with Documentation:**
- `Services/AsaasService.cs` - Asaas API integration
- `Services/ChargeService.cs` - Charge business logic
- `Services/BelvoService.cs` - Open Finance integration
- `Entities/*.cs` - Domain models
- `Models/*.cs` - DTOs and contracts

#### Frontend (fast-pix-nuxt/)

| Location | Type | Content |
|----------|------|---------|
| `fast-pix-nuxt/README.md` | Guide | Setup, architecture, pages, troubleshooting |
| `fast-pix-nuxt/composables/*.ts` | Code | JSDoc documentation in TypeScript composables |
| `fast-pix-nuxt/pages/*.vue` | Code | Vue components with inline comments |

**Key TypeScript Files with Documentation:**
- `composables/useAuth.ts` - Keycloak authentication
- `composables/useFastPixApi.ts` - API client with auto-refresh
- `stores/auth.ts` - Authentication state management
- `types/api.ts` - TypeScript type definitions

#### Infrastructure (infra/)

| Location | Type | Content |
|----------|------|---------|
| `infra/README.md` | Guide | Infrastructure setup, Docker, Kubernetes |
| `Tiltfile` | Config | Tilt orchestration with comments |
| `infra/dev/docker-compose.yml` | Config | Development environment services |

### Process Documentation (Auto Run Docs/)

| File | Content |
|------|---------|
| `Initiation/Phase-01-Database-Foundation-And-Entities.md` | Database setup phase |
| `Initiation/Phase-02-Subscription-Services-And-Endpoints.md` | Services implementation |
| `Initiation/Phase-03-Test-Project-Setup-And-Unit-Tests.md` | Test infrastructure |
| `Initiation/Phase-04-SpecFlow-BDD-Tests.md` | BDD tests setup |
| `Initiation/Phase-05-Integration-Tests-And-Final-Validation.md` | Integration tests |

### Test Documentation

| Location | Type | Content |
|----------|------|---------|
| `tests/load/fastpix.k6.js` | Script | k6 load test with comments |
| `postman/FastPix.postman_collection.json` | Collection | Postman API tests |
| `FastPixBff.Specs/Features/*.feature` | BDD | Gherkin scenarios |

## 🤖 AI Agent Quick Reference

### Understanding the Project

**Start here in order:**
1. [CONTEXT.md](../CONTEXT.md) - Complete overview, architecture, conventions
2. [README.md](../README.md) - Quick start and high-level features
3. [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) - Technical architecture details
4. [API.md](./API.md) - API contracts and examples

### Making Code Changes

**Before modifying code:**
1. Check [CONTEXT.md](../CONTEXT.md) for coding conventions
2. Review existing code documentation (XML/JSDoc comments)
3. Follow established patterns in similar files
4. Update documentation if changing public APIs

**Backend (C#):**
- Add XML documentation to public classes/methods
- Follow async/await patterns with CancellationToken
- Use ConfigureAwait(false) for library code
- Add proper exception handling with AsaasException/BelvoException

**Frontend (TypeScript):**
- Add JSDoc to exported functions/composables
- Use TypeScript types from `types/api.ts`
- Follow Composition API patterns
- Maintain reactive state with Pinia stores

### Adding Features

**Required steps:**
1. Update domain models in `Entities/` if needed
2. Add service methods with XML documentation
3. Create/update DTOs in `Models/`
4. Add API endpoint with authentication
5. Update API.md with new endpoint
6. Add tests (SpecFlow, unit, or integration)
7. Update CONTEXT.md if architecture changes

### Testing

**Test execution order:**
1. Unit tests: `dotnet test FastPixBff.Specs`
2. API tests: `newman run postman/FastPix.postman_collection.json`
3. Load tests: `k6 run tests/load/fastpix.k6.js`

**BDD tests location:** `FastPixBff.Specs/Features/*.feature`

### Architecture Decisions

Key architectural patterns documented in [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md):
- BFF (Backend for Frontend) pattern
- Service layer with dependency injection
- Repository pattern with EF Core
- JWT + Keycloak authentication
- OpenTelemetry observability
- Circuit breaker for external APIs

## 🔍 Finding Information

### By Topic

| Topic | Primary Source | Secondary Sources |
|-------|----------------|-------------------|
| **API Endpoints** | [API.md](./API.md) | FastPixBff/Program.cs, Swagger |
| **Authentication** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | FastPixBff/Auth/, useAuth.ts |
| **Database Schema** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | FastPixBff/Entities/, Migrations/ |
| **Error Handling** | [ERROR_CODES.md](./ERROR_CODES.md) | Service classes exceptions |
| **Performance** | FastPixBff/docs/BENCHMARK.md | TECHNICAL_SPEC.md |
| **Testing** | [TESTING.md](./TESTING.md) | FastPixBff.Specs/, tests/ |
| **Deployment** | infra/README.md | Tiltfile, docker-compose.yml |
| **Observability** | [TECHNICAL_SPEC.md](./TECHNICAL_SPEC.md) | Program.cs OpenTelemetry setup |

### By File Type

**API Contracts (Request/Response):**
- Backend: `FastPixBff/Models/*.cs`
- Frontend: `fast-pix-nuxt/types/api.ts`

**Business Logic:**
- Backend: `FastPixBff/Services/*.cs`
- Frontend: `fast-pix-nuxt/composables/*.ts`

**Data Access:**
- Context: `FastPixBff/Data/FastPixDbContext.cs`
- Entities: `FastPixBff/Entities/*.cs`
- Migrations: `FastPixBff/Migrations/*.cs`

**Configuration:**
- Backend: `FastPixBff/appsettings.json`, `appsettings.Development.json`
- Frontend: `fast-pix-nuxt/.env`, `nuxt.config.ts`
- Infrastructure: `Tiltfile`, `docker-compose.yml`

## 📋 Documentation Standards

### C# (XML Documentation)

```csharp
/// <summary>
/// Brief description of the method/class.
/// </summary>
/// <param name="paramName">Parameter description.</param>
/// <returns>Return value description.</returns>
/// <exception cref="ExceptionType">When this exception is thrown.</exception>
public async Task<Result> MethodAsync(string paramName, CancellationToken ct = default)
{
    // Implementation
}
```

### TypeScript (JSDoc)

```typescript
/**
 * Brief description of the function/composable.
 * 
 * @param {ParamType} paramName - Parameter description
 * @returns {ReturnType} Return value description
 * 
 * @example
 * ```typescript
 * const result = myFunction('value')
 * console.log(result)
 * ```
 */
export const myFunction = (paramName: ParamType): ReturnType => {
  // Implementation
}
```

### Markdown

- Use hierarchical headings (# ## ### ####)
- Include code examples with syntax highlighting
- Use tables for structured data
- Add diagrams when helpful (Mermaid, ASCII art)
- Link to related documentation

## 🔄 Keeping Documentation Updated

When making changes, update:

1. **Code Documentation** - Always
   - XML/JSDoc comments for public APIs
   - Inline comments for complex logic

2. **API.md** - If API changes
   - New/modified endpoints
   - Changed request/response schemas
   - New authentication requirements

3. **CONTEXT.md** - If architecture changes
   - New components or services
   - Changed patterns or conventions
   - Updated tech stack

4. **README.md** - If high-level features change
   - New major features
   - Changed quick start steps
   - Updated architecture diagram

5. **ERROR_CODES.md** - If new errors added
   - New error types
   - Changed error responses

## 📖 External References

- **Asaas API**: https://docs.asaas.com
- **Belvo API**: https://docs.belvo.com
- **ASP.NET Core**: https://docs.microsoft.com/aspnet/core
- **Nuxt**: https://nuxt.com/docs
- **Keycloak**: https://www.keycloak.org/documentation
- **OpenTelemetry**: https://opentelemetry.io/docs
- **SpecFlow**: https://docs.specflow.org
- **k6**: https://k6.io/docs

---

**For AI Agents**: This index provides a roadmap to all project documentation. Start with [CONTEXT.md](../CONTEXT.md) for complete project understanding, then refer to specific documents as needed for detailed information.
