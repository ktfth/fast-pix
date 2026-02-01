# Phase 01: Database Foundation and Entities

Esta fase estabelece a fundação do sistema de assinaturas com banco de dados MSSQL. Ao final, teremos o Entity Framework Core configurado, as entidades de domínio criadas (Subscriber, Charge), migrações aplicadas e o banco de dados funcional. O projeto compilará e a API health check confirmará que tudo está conectado.

## Tasks

- [x] Adicionar pacotes NuGet necessários ao projeto FastPixBff:
  - Microsoft.EntityFrameworkCore.SqlServer (versão compatível com .NET 10)
  - Microsoft.EntityFrameworkCore.Design (para migrações)
  - Microsoft.EntityFrameworkCore.Tools (para comandos dotnet ef)
  ✓ Adicionado versão 10.0.1 de todos os pacotes EF Core. Build e restore bem-sucedidos.

- [x] Criar as entidades de domínio em `FastPixBff/Entities/`:
  - `Subscriber.cs` - Assinante com campos: Id (Guid), Name, CpfCnpj, Email, MobilePhone, AsaasCustomerId, CreatedAt, UpdatedAt
  - `Charge.cs` - Cobrança com campos: Id (Guid), SubscriberId (FK), AsaasPaymentId, Amount, Status (enum), DueDate, PaidAt, PixPayload, PixEncodedImage, ExternalReference, CreatedAt, UpdatedAt
  - `ChargeStatus.cs` - Enum com valores: Pending, Confirmed, Received, Overdue, Refunded, Canceled
  ✓ Entidades criadas em FastPixBff/Entities/: ChargeStatus.cs (enum), Subscriber.cs (com navegação para Charges), Charge.cs (com FK para Subscriber). Build bem-sucedido.

- [x] Criar o DbContext em `FastPixBff/Data/`:
  - `FastPixDbContext.cs` com DbSets para Subscriber e Charge
  - Configurar relacionamento: Subscriber tem muitas Charges (1:N)
  - Configurar índices em CpfCnpj (único), AsaasCustomerId, AsaasPaymentId
  - Usar Fluent API para configurações de precisão decimal e tamanhos de string
  ✓ FastPixDbContext criado em FastPixBff/Data/FastPixDbContext.cs com DbSets, relacionamento 1:N, índices (CpfCnpj único, AsaasCustomerId, AsaasPaymentId), e Fluent API para precisão decimal (18,2) e tamanhos de string. Build bem-sucedido.

- [x] Configurar a connection string e registrar o DbContext:
  - Adicionar ConnectionStrings:DefaultConnection em appsettings.json apontando para MSSQL local
  - Adicionar ConnectionStrings:DefaultConnection em appsettings.Development.json com Server=localhost;Database=FastPixBff;Trusted_Connection=True;TrustServerCertificate=True
  - Registrar FastPixDbContext no Program.cs com UseSqlServer
  ✓ Connection string adicionada em appsettings.json e appsettings.Development.json. FastPixDbContext registrado em Program.cs com AddDbContext e UseSqlServer. Build bem-sucedido.

- [x] Criar a migração inicial e aplicar ao banco:
  - Executar `dotnet ef migrations add InitialCreate --project FastPixBff`
  - Executar `dotnet ef database update --project FastPixBff`
  - Verificar que as tabelas Subscribers e Charges foram criadas
  ✓ Migração InitialCreate criada em FastPixBff/Migrations/20260131152021_InitialCreate.cs. Banco de dados FastPixBff criado no MSSQL local. Tabelas Subscribers e Charges criadas com sucesso, incluindo índices (CpfCnpj único, AsaasCustomerId, AsaasPaymentId, SubscriberId) e relacionamento FK com cascade delete.

- [x] Atualizar o endpoint /health para verificar conexão com banco:
  - Injetar FastPixDbContext no endpoint
  - Adicionar verificação de CanConnectAsync
  - Retornar status do banco na resposta (database: "connected" ou "disconnected")
  ✓ Endpoint /health atualizado em Program.cs:42-56. O endpoint agora injeta FastPixDbContext, usa CanConnectAsync para verificar conexão, e retorna { status: "ok", database: "connected" | "disconnected" }. Build bem-sucedido.

- [x] Compilar o projeto e verificar que a API inicia corretamente:
  - Executar `dotnet build FastPixBff`
  - Executar `dotnet run --project FastPixBff` brevemente para confirmar startup
  - Acessar /health e confirmar resposta com status do banco
  ✓ Build executado com sucesso (0 warnings, 0 erros). API iniciada corretamente na porta 5177. Endpoint /health retorna HTTP 200 com {"status":"ok","database":"connected"}, confirmando conexão com o banco de dados MSSQL.
