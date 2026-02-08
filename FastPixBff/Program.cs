using System.Globalization;
using System.IO.Compression;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using FastPixBff.Auth;
using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using FastPixBff.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Logs;

// ===== THREAD POOL PARA ALTA CONCORRÊNCIA =====
ThreadPool.SetMinThreads(200, 200);

var builder = WebApplication.CreateBuilder(args);

// ===== KESTREL PERFORMANCE =====
builder.WebHost.ConfigureKestrel(k =>
{
    k.Limits.MaxConcurrentConnections = builder.Configuration.GetValue("Kestrel:MaxConcurrentConnections", 1000);
    k.Limits.MaxConcurrentUpgradedConnections = builder.Configuration.GetValue("Kestrel:MaxConcurrentUpgradedConnections", 1000);
    k.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10MB
    k.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(120);
    k.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});

// ===== AUTHENTICATION (JWT + KEYCLOAK + API KEY) =====
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? new JwtSettings();
var keycloakSettings = builder.Configuration.GetSection(KeycloakSettings.SectionName).Get<KeycloakSettings>()
    ?? new KeycloakSettings();
var apiKeySettings = builder.Configuration.GetSection(ApiKeySettings.SectionName).Get<ApiKeySettings>()
    ?? new ApiKeySettings();

if (string.IsNullOrWhiteSpace(jwtSettings.Secret) || jwtSettings.Secret.Length < 32)
{
    throw new InvalidOperationException("Jwt:Secret deve ter ao menos 32 caracteres.");
}

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<KeycloakSettings>(builder.Configuration.GetSection(KeycloakSettings.SectionName));
builder.Services.Configure<ApiKeySettings>(builder.Configuration.GetSection(ApiKeySettings.SectionName));
builder.Services.Configure<AuthSeedOptions>(builder.Configuration.GetSection(AuthSeedOptions.SectionName));
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "smart";
    })
    .AddPolicyScheme("smart", "API Key ou JWT", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            if (!string.IsNullOrWhiteSpace(apiKeySettings.HeaderName) &&
                context.Request.Headers.ContainsKey(apiKeySettings.HeaderName))
            {
                return "api-key";
            }

            var authHeader = context.Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader["Bearer ".Length..].Trim();
                var issuer = TryGetIssuer(token);
                if (!string.IsNullOrWhiteSpace(keycloakSettings.Authority) &&
                    issuer is not null &&
                    IsKeycloakIssuer(issuer, keycloakSettings))
                {
                    return "keycloak";
                }
            }

            return "internal-jwt";
        };
    })
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>("api-key", _ => { })
    .AddJwtBearer("internal-jwt", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.NameIdentifier
        };
    })
    .AddJwtBearer("keycloak", options =>
    {
        if (!string.IsNullOrWhiteSpace(keycloakSettings.Authority))
        {
            options.Authority = keycloakSettings.Authority;
        }

        if (!string.IsNullOrWhiteSpace(keycloakSettings.Audience))
        {
            options.Audience = keycloakSettings.Audience;
        }

        options.RequireHttpsMetadata = keycloakSettings.RequireHttpsMetadata;
        var validIssuers = BuildValidIssuers(keycloakSettings).ToArray();
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = !string.IsNullOrWhiteSpace(keycloakSettings.Audience),
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = keycloakSettings.Authority,
            ValidIssuers = validIssuers.Length > 0 ? validIssuers : null,
            ValidAudience = keycloakSettings.Audience,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("charges:read", policy =>
        policy.RequireAssertion(ctx => HasAccess(ctx.User, "charges:read", "charges:write", "charges:*")));
    options.AddPolicy("charges:write", policy =>
        policy.RequireAssertion(ctx => HasAccess(ctx.User, "charges:write", "charges:*")));
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// ===== CORS PARA NUXT APP =====
builder.Services.AddCors(options =>
{
    options.AddPolicy("NuxtApp", policy =>
    {
        policy.WithOrigins(
                  "http://localhost:3000",
                  "http://127.0.0.1:3000",
                  "http://localhost:3001",
                  "http://127.0.0.1:3001")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// ===== CONFIGURAÇÕES DE PRODUÇÃO =====
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<BrotliCompressionProvider>();
    o.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddSlidingWindowLimiter("api", opt =>
    {
        opt.PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 1000);
        opt.Window = TimeSpan.FromSeconds(10);
        opt.SegmentsPerWindow = 5;
        opt.QueueLimit = builder.Configuration.GetValue("RateLimiting:QueueLimit", 100);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    o.AddSlidingWindowLimiter("webhook", opt =>
    {
        opt.PermitLimit = builder.Configuration.GetValue("RateLimiting:WebhookPermitLimit", 500);
        opt.Window = TimeSpan.FromSeconds(10);
        opt.SegmentsPerWindow = 5;
    });
});

// Swagger (OpenAPI)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database com retry e pooling
builder.Services.AddDbContextPool<FastPixDbContext>(o =>
{
    o.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql =>
        {
            sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            sql.CommandTimeout(15);
        });
}, poolSize: 256);

// Serviços
builder.Services.AddScoped<IChargeService, ChargeService>();
builder.Services.AddScoped<IPolicyEngineService, PolicyEngineService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();

// Health checks
var asaasBaseUrl = builder.Configuration["Asaas:BaseUrl"] ?? "https://api-sandbox.asaas.com/v3/";
var belvoBaseUrl = builder.Configuration["Belvo:BaseUrl"] ?? "https://api.belvo.com";
builder.Services.AddHealthChecks()
    .AddSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "database",
        failureStatus: HealthStatus.Degraded,
        tags: ["db", "sql"])
    .AddUrlGroup(
        new Uri(asaasBaseUrl),
        name: "asaas-api",
        failureStatus: HealthStatus.Degraded,
        tags: ["external", "asaas"]);

if (!builder.Configuration.GetValue<bool>("Belvo:UseMock"))
{
    builder.Services.AddHealthChecks()
        .AddUrlGroup(
            new Uri(belvoBaseUrl),
            name: "belvo-api",
            failureStatus: HealthStatus.Degraded,
            tags: ["external", "belvo"]);
}

// Serviço Asaas
if (builder.Configuration.GetValue<bool>("Asaas:UseMock"))
{
    builder.Services.AddSingleton<IAsaasService, MockAsaasService>();
}
else
{
    builder.Services.AddHttpClient<IAsaasService, AsaasService>((sp, http) =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        http.BaseAddress = new Uri(config["Asaas:BaseUrl"] ?? asaasBaseUrl);
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        http.DefaultRequestHeaders.Add("User-Agent", config["Asaas:UserAgent"] ?? "FastPixBff/1.0");
        http.DefaultRequestHeaders.Add("access_token", config["Asaas:AccessToken"]);
        http.Timeout = TimeSpan.FromSeconds(30);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        MaxConnectionsPerServer = 50,
        EnableMultipleHttp2Connections = true
    })
    .AddStandardResilienceHandler(o =>
    {
        o.Retry.MaxRetryAttempts = 3;
        o.Retry.Delay = TimeSpan.FromMilliseconds(500);
        o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
        o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
        o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
    });
}

// Serviço Open Finance (Belvo)
if (builder.Configuration.GetValue<bool>("Belvo:UseMock", true))
{
    builder.Services.AddSingleton<IOpenFinanceService, MockBelvoService>();
}
else
{
    builder.Services.AddHttpClient<IOpenFinanceService, BelvoService>((sp, http) =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var secretId = config["Belvo:SecretId"] ?? "";
        var secretPassword = config["Belvo:SecretPassword"] ?? "";
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{secretId}:{secretPassword}"));

        http.BaseAddress = new Uri(config["Belvo:BaseUrl"] ?? belvoBaseUrl);
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        http.DefaultRequestHeaders.Add("Authorization", $"Basic {credentials}");
        http.Timeout = TimeSpan.FromSeconds(30);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        MaxConnectionsPerServer = 50,
        EnableMultipleHttp2Connections = true
    })
    .AddStandardResilienceHandler(o =>
    {
        o.Retry.MaxRetryAttempts = 3;
        o.Retry.Delay = TimeSpan.FromMilliseconds(500);
        o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
        o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
        o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
    });
}

builder.Services.AddProblemDetails();

// ===== OPENTELEMETRY =====
var otelServiceName = builder.Configuration.GetValue("Otel:ServiceName", "fastpix-bff");
var otelExporterEndpoint = builder.Configuration.GetValue("Otel:ExporterEndpoint", "http://localhost:4317");

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(otelServiceName))
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation(o => o.SetDbStatementForText = true)
            .AddOtlpExporter(o => o.Endpoint = new Uri(otelExporterEndpoint));
    })
    .WithMetrics(metrics =>
    {
        metrics
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(otelServiceName))
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddPrometheusExporter();
    });

builder.Logging.AddOpenTelemetry(logging =>
{
    logging.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(otelServiceName));
    logging.IncludeScopes = true;
    logging.IncludeFormattedMessage = true;
    logging.AddOtlpExporter(o => o.Endpoint = new Uri(otelExporterEndpoint));
});

var app = builder.Build();

var docsEnabled = builder.Configuration.GetValue("Docs:Enabled", true);
var docsRoutePrefix = builder.Configuration["Docs:RoutePrefix"] ?? "docs";

// ===== AUTH SEED =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FastPixDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    if (db.Database.IsRelational())
    {
        MigrateWithRetryAsync(db, logger).GetAwaiter().GetResult();
    }
    else
    {
        db.Database.EnsureCreated();
    }
    var authSeed = scope.ServiceProvider.GetRequiredService<IOptions<AuthSeedOptions>>().Value;
    AuthSeeder.SeedAsync(db, authSeed, logger).GetAwaiter().GetResult();
}

// ===== MIDDLEWARE =====
app.UseExceptionHandler(error =>
{
    error.Run(async ctx =>
    {
        var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
        var logger = ctx.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Erro nao tratado: {Message}", ex?.Message);

        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            title = "Erro interno do servidor",
            status = 500,
            traceId = ctx.TraceIdentifier
        });
    });
});

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseResponseCompression();
app.UseCors("NuxtApp"); // CORS antes de autenticação
app.UseRateLimiter();
app.UseStaticFiles();

if (docsEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
    {
        o.RoutePrefix = docsRoutePrefix;
        o.SwaggerEndpoint("/swagger/v1/swagger.json", "FastPix BFF API v1");
        o.EnablePersistAuthorization();
        o.InjectJavascript("/swagger-auth.js");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapPrometheusScrapingEndpoint() // /metrics
    .AllowAnonymous()
    .DisableRateLimiting();

// ===== ENDPOINTS =====

// Health checks
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            duration = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds,
                error = e.Value.Exception?.Message
            })
        });
    }
}).AllowAnonymous();

app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous()
    .ExcludeFromDescription()
    .DisableRateLimiting();

// Root
app.MapGet("/", () => Results.Ok(new { name = "FastPix" }))
    .AllowAnonymous()
    .ExcludeFromDescription();

app.MapGet("/health/ready", async (FastPixDbContext db, CancellationToken ct) =>
{
    try
    {
        await db.Database.CanConnectAsync(ct);
        return Results.Ok(new { status = "ready" });
    }
    catch
    {
        return Results.StatusCode(503);
    }
})
.AllowAnonymous()
.ExcludeFromDescription();

// === AUTH ===
app.MapPost("/auth/token", async (
    TokenRequest request,
    FastPixDbContext db,
    ITokenService tokenService,
    CancellationToken ct) =>
{
    var client = await db.ApiClients
        .FirstOrDefaultAsync(c => c.ClientId == request.ClientId && c.IsActive, ct);

    if (client == null)
        return Results.Unauthorized();

    // Verificar secret
    if (!SecretHasher.Verify(request.ClientSecret, client.SecretHash))
        return Results.Unauthorized();

    // Atualizar último acesso
    client.LastAccessAt = DateTime.UtcNow;
    await db.SaveChangesAsync(ct);

    var scopes = client.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries);
    var token = tokenService.GenerateToken(client.ClientId, client.Name, scopes);

    return Results.Ok(new
    {
        accessToken = token,
        tokenType = "Bearer",
        expiresIn = jwtSettings.ExpirationMinutes * 60
    });
})
.AllowAnonymous()
.WithName("GetToken")
.WithDescription("Gera token JWT para autenticação");

// === CHARGES ===
app.MapPost("/api/charges/pix", [Authorize(Policy = "charges:write")] async (
    PixChargeRequest req,
    IChargeService chargeService,
    HttpContext ctx,
    CancellationToken ct) =>
{
    var errors = ValidatePixChargeRequest(req);
    if (errors.Count > 0)
        return Results.ValidationProblem(errors);

    var clientId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? ctx.User.FindFirstValue("sub")
        ?? ctx.User.FindFirstValue(ClaimTypes.Name);
    var ipAddress = ctx.Connection.RemoteIpAddress?.ToString();

    try
    {
        var charge = await chargeService.CreateChargeAsync(req, clientId, ipAddress, ct);

    return Results.Ok(new PixChargeResponse(
            charge.AsaasPaymentId!,
            charge.Status.ToString().ToUpperInvariant(),
            charge.SubscriberId.ToString(),
            charge.PixEncodedImage,
            charge.PixPayload,
            charge.PixExpiresAt?.ToString("o"),
            charge.DueDate.ToString("yyyy-MM-dd")));
    }
    catch (AsaasException ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: (int)ex.StatusCode,
            title: "Erro ao criar cobranca Pix");
    }
})
.RequireRateLimiting("api")
.WithName("CreatePixCharge")
.WithDescription("Cria uma nova cobrança Pix");

app.MapGet("/api/charges/{id}", [Authorize(Policy = "charges:read")] async (
    string id,
    IChargeService chargeService,
    CancellationToken ct) =>
{
    Charge? charge = null;

    // Tentar buscar por GUID
    if (Guid.TryParse(id, out var guid))
    {
        charge = await chargeService.GetChargeByIdAsync(guid, ct);
    }

    // Tentar buscar por AsaasId
    charge ??= await chargeService.GetChargeByAsaasIdAsync(id, ct);

    if (charge == null)
        return Results.NotFound(new { error = "Cobranca nao encontrada" });

    return Results.Ok(new
    {
        id = charge.AsaasPaymentId ?? charge.Id.ToString(),
        asaasPaymentId = charge.AsaasPaymentId,
        status = charge.Status.ToString().ToUpperInvariant(),
        amount = charge.Amount,
        dueDate = charge.DueDate.ToString("yyyy-MM-dd"),
        paidAt = charge.PaidAt?.ToString("o"),
        createdAt = charge.CreatedAt.ToString("o"),
        subscriber = new
        {
            id = charge.Subscriber.Id,
            name = charge.Subscriber.Name,
            cpfCnpj = charge.Subscriber.GetMaskedCpfCnpj(), // LGPD: mascarado
            email = charge.Subscriber.GetMaskedEmail() // LGPD: mascarado
        }
    });
})
.RequireRateLimiting("api")
.WithName("GetCharge")
.WithDescription("Consulta uma cobrança por ID");

app.MapGet("/api/charges", [Authorize(Policy = "charges:read")] async (
    string? externalReference,
    IChargeService chargeService,
    CancellationToken ct) =>
{
    if (string.IsNullOrEmpty(externalReference))
        return Results.BadRequest(new { error = "externalReference e obrigatorio" });

    var charge = await chargeService.GetChargeByExternalReferenceAsync(externalReference, ct);

    if (charge == null)
        return Results.NotFound(new { error = "Cobranca nao encontrada" });

    return Results.Ok(new
    {
        id = charge.AsaasPaymentId ?? charge.Id.ToString(),
        asaasPaymentId = charge.AsaasPaymentId,
        status = charge.Status.ToString().ToUpperInvariant(),
        amount = charge.Amount,
        dueDate = charge.DueDate.ToString("yyyy-MM-dd"),
        paidAt = charge.PaidAt?.ToString("o")
    });
})
.RequireRateLimiting("api")
.WithName("GetChargeByReference")
.WithDescription("Consulta cobrança por referência externa");

app.MapGet("/api/charges/list", [Authorize(Policy = "charges:read")] async (
    int page,
    int pageSize,
    string? status,
    DateTime? fromDate,
    DateTime? toDate,
    IChargeService chargeService,
    CancellationToken ct) =>
{
    ChargeStatus? statusFilter = null;
    if (!string.IsNullOrEmpty(status) && Enum.TryParse<ChargeStatus>(status, true, out var parsed))
    {
        statusFilter = parsed;
    }

    var (items, totalCount) = await chargeService.ListChargesAsync(
        page > 0 ? page : 1,
        pageSize > 0 && pageSize <= 100 ? pageSize : 20,
        statusFilter,
        fromDate,
        toDate,
        ct);

    return Results.Ok(new
    {
        items = items.Select(c => new
        {
            id = c.AsaasPaymentId ?? c.Id.ToString(),
            asaasPaymentId = c.AsaasPaymentId,
            status = c.Status.ToString().ToUpperInvariant(),
            amount = c.Amount,
            dueDate = c.DueDate.ToString("yyyy-MM-dd"),
            paidAt = c.PaidAt?.ToString("o"),
            createdAt = c.CreatedAt.ToString("o"),
            subscriberName = c.Subscriber.Name
        }),
        totalCount,
        page = page > 0 ? page : 1,
        pageSize = pageSize > 0 && pageSize <= 100 ? pageSize : 20
    });
})
.RequireRateLimiting("api")
.WithName("ListCharges")
.WithDescription("Lista cobranças com paginação e filtros");

app.MapGet("/api/charges/stats", [Authorize(Policy = "charges:read")] async (
    IChargeService chargeService,
    CancellationToken ct) =>
{
    var stats = await chargeService.GetStatsAsync(ct);

    return Results.Ok(new
    {
        totalToday = stats.TotalToday,
        pendingCount = stats.PendingCount,
        receivedCount = stats.ReceivedCount,
        totalAmountToday = stats.TotalAmountToday,
        totalAmountReceived = stats.TotalAmountReceived
    });
})
.RequireRateLimiting("api")
.WithName("GetChargeStats")
.WithDescription("Retorna estatísticas de cobranças");

// === OPEN FINANCE ===
app.MapPost("/api/open-finance/validate-capacity", [Authorize(Policy = "charges:read")] async (
    OpenFinanceCapacityRequest request,
    IOpenFinanceService openFinance,
    CancellationToken ct) =>
{
    var errors = new Dictionary<string, string[]>();

    if (string.IsNullOrWhiteSpace(request.DocumentId))
        errors["documentId"] = ["documentId e obrigatorio"];
    if (request.ClaimedAmount <= 0)
        errors["claimedAmount"] = ["claimedAmount deve ser maior que zero"];

    if (errors.Count > 0)
        return Results.ValidationProblem(errors);

    try
    {
        var result = await openFinance.ValidateCapacityAsync(request, ct);
        return Results.Ok(result);
    }
    catch (BelvoException ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: (int)ex.StatusCode,
            title: "Erro ao consultar Open Finance");
    }
})
.RequireRateLimiting("api")
.WithName("ValidateOpenFinanceCapacity")
.WithDescription("Valida capacidade financeira via Open Finance (Belvo)");

// === MEMBERSHIP ===

// Consulta de estado atual do membership (para o membro)
app.MapGet("/api/membership/current", [Authorize] async (
    HttpContext ctx,
    IMembershipService membershipService,
    CancellationToken ct) =>
{
    var subscriberId = GetSubscriberIdFromUser(ctx.User);
    if (subscriberId == null)
        return Results.Problem("SubscriberId não encontrado no token", statusCode: 400);

    try
    {
        var response = await membershipService.GetCurrentStateAsync(subscriberId.Value, ct);
        return Results.Ok(response);
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.RequireRateLimiting("api")
.WithName("GetCurrentMembership")
.WithDescription("Consulta estado atual do membership");

// Histórico de mudanças (para o membro)
app.MapGet("/api/membership/history", [Authorize] async (
    HttpContext ctx,
    IMembershipService membershipService,
    int page = 1,
    int pageSize = 20,
    CancellationToken ct = default) =>
{
    var subscriberId = GetSubscriberIdFromUser(ctx.User);
    if (subscriberId == null)
        return Results.Problem("SubscriberId não encontrado no token", statusCode: 400);

    if (page < 1 || pageSize < 1 || pageSize > 100)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["page"] = ["Page deve ser >= 1"],
            ["pageSize"] = ["PageSize deve estar entre 1 e 100"]
        });

    try
    {
        var response = await membershipService.GetHistoryAsync(subscriberId.Value, page, pageSize, ct);
        return Results.Ok(response);
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.RequireRateLimiting("api")
.WithName("GetMembershipHistory")
.WithDescription("Consulta histórico de mudanças do membership");

// Revalidação sob demanda
app.MapPost("/api/membership/revalidate", [Authorize] async (
    HttpContext ctx,
    IMembershipService membershipService,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    var subscriberId = GetSubscriberIdFromUser(ctx.User);
    if (subscriberId == null)
        return Results.Problem("SubscriberId não encontrado no token", statusCode: 400);

    try
    {
        var trackingId = await membershipService.RequestRevalidationAsync(subscriberId.Value, ct);
        var estimatedCompletion = DateTime.UtcNow.AddMinutes(5);
        
        return Results.Accepted("/api/membership/current", new
        {
            message = "Revalidação iniciada",
            estimatedCompletionAt = estimatedCompletion,
            trackingId
        });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: 400);
    }
})
.RequireRateLimiting("api")
.WithName("RevalidateMembership")
.WithDescription("Solicita revalidação do membership");

// === MEMBERSHIP ADMIN ===

// Consulta administrativa (detalhes completos incluindo score)
app.MapGet("/api/admin/membership/{subscriberId:guid}", [Authorize] async (
    Guid subscriberId,
    IMembershipService membershipService,
    HttpContext ctx,
    CancellationToken ct) =>
{
    // TODO: Verificar role admin
    // if (!ctx.User.HasClaim("role", "membership:admin"))
    //     return Results.Forbid();

    try
    {
        var response = await membershipService.GetAdminDetailsAsync(subscriberId, ct);
        return Results.Ok(response);
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.RequireRateLimiting("api")
.WithName("GetMembershipAdmin")
.WithDescription("Consulta detalhes administrativos do membership (admin only)");

// Override manual de Tier
app.MapPost("/api/admin/membership/{subscriberId:guid}/override", [Authorize] async (
    Guid subscriberId,
    MembershipOverrideRequest request,
    IMembershipService membershipService,
    HttpContext ctx,
    CancellationToken ct) =>
{
    // TODO: Verificar role admin
    // if (!ctx.User.HasClaim("role", "membership:admin"))
    //     return Results.Forbid();

    var adminId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? ctx.User.FindFirstValue("sub")
        ?? "unknown";
    
    var adminName = ctx.User.FindFirstValue(ClaimTypes.Name)
        ?? ctx.User.FindFirstValue("preferred_username")
        ?? "Unknown Admin";

    if (string.IsNullOrWhiteSpace(request.Tier) || string.IsNullOrWhiteSpace(request.Reason))
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["tier"] = ["Tier é obrigatório"],
            ["reason"] = ["Reason é obrigatório"]
        });

    if (request.DurationDays < 1 || request.DurationDays > 365)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["durationDays"] = ["DurationDays deve estar entre 1 e 365"]
        });

    try
    {
        var response = await membershipService.ApplyOverrideAsync(
            subscriberId, request, adminId, adminName, ct);
        return Results.Ok(response);
    }
    catch (ArgumentException ex)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["tier"] = [ex.Message]
        });
    }
    catch (InvalidOperationException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.RequireRateLimiting("api")
.WithName("ApplyMembershipOverride")
.WithDescription("Aplica override manual de Tier (admin only)");

// === WEBHOOK ===
app.MapPost("/webhooks/asaas", async (
    HttpRequest http,
    IAsaasService asaas,
    IChargeService chargeService,
    IMembershipService membershipService,
    FastPixDbContext db,
    ILogger<Program> log,
    CancellationToken ct) =>
{
    if (!string.IsNullOrWhiteSpace(asaas.WebhookToken))
    {
        if (!http.Headers.TryGetValue("asaas-access-token", out var token) || token != asaas.WebhookToken)
        {
            log.LogWarning("Webhook rejeitado: token invalido");
            return Results.Unauthorized();
        }
    }

    AsaasWebhookEvent? payload;
    try
    {
        payload = await http.ReadFromJsonAsync<AsaasWebhookEvent>(ct);
    }
    catch
    {
        return Results.BadRequest(new { error = "Payload invalido." });
    }

    if (payload?.Payment == null)
        return Results.BadRequest(new { error = "Payload invalido." });

    log.LogInformation("Webhook: {Event}, PaymentId: {Id}", payload.Event, payload.Payment.Id);

    // Mapear status do Asaas para status local
    var newStatus = MapAsaasStatus(payload.Payment.Status);
    if (newStatus.HasValue)
    {
        await chargeService.UpdateChargeStatusAsync(payload.Payment.Id, newStatus.Value, "WEBHOOK", null, ct);
    }
    
    // Atualizar membership baseado em evento de pagamento
    try
    {
        var charge = await db.Charges
            .FirstOrDefaultAsync(c => c.AsaasPaymentId == payload.Payment.Id, ct);
        
        if (charge != null)
        {
            var paymentStatus = payload.Event switch
            {
                "PAYMENT_RECEIVED" => "RECEIVED",
                "PAYMENT_CONFIRMED" => "RECEIVED",
                "PAYMENT_OVERDUE" => "OVERDUE",
                "PAYMENT_DELETED" => "CANCELLED",
                _ => null
            };
            
            if (paymentStatus != null)
            {
                await membershipService.UpdatePaymentStatusAsync(charge.SubscriberId, paymentStatus, ct);
                log.LogInformation("Membership atualizado para subscriber {SubscriberId} com status {Status}",
                    charge.SubscriberId, paymentStatus);
            }
        }
    }
    catch (Exception ex)
    {
        log.LogError(ex, "Erro ao atualizar membership no webhook");
        // Não falhar o webhook por erro no membership
    }

    return Results.Ok(new { received = true });
})
.AllowAnonymous()
.RequireRateLimiting("webhook")
.WithName("AsaasWebhook")
.ExcludeFromDescription();

app.Run();

// ===== HELPERS =====

static Dictionary<string, string[]> ValidatePixChargeRequest(PixChargeRequest req)
{
    var errors = new Dictionary<string, string[]>();

    if (string.IsNullOrWhiteSpace(req.Name))
        errors["name"] = ["Nome do cliente e obrigatorio."];
    else if (req.Name.Length > 200)
        errors["name"] = ["Nome deve ter no maximo 200 caracteres."];

    if (string.IsNullOrWhiteSpace(req.CpfCnpj))
        errors["cpfCnpj"] = ["CPF/CNPJ e obrigatorio."];
    else if (!IsValidCpfCnpj(req.CpfCnpj))
        errors["cpfCnpj"] = ["CPF/CNPJ invalido."];

    if (req.Amount <= 0)
        errors["amount"] = ["Valor deve ser maior que zero."];
    else if (req.Amount > 999999999.99m)
        errors["amount"] = ["Valor excede o limite permitido."];

    if (req.Email is not null && req.Email.Length > 254)
        errors["email"] = ["Email deve ter no maximo 254 caracteres."];

    if (req.Description is not null && req.Description.Length > 500)
        errors["description"] = ["Descricao deve ter no maximo 500 caracteres."];

    return errors;
}

static bool IsValidCpfCnpj(string value)
{
    var digits = new string(value.Where(char.IsDigit).ToArray());
    return digits.Length == 11 || digits.Length == 14;
}

static ChargeStatus? MapAsaasStatus(string asaasStatus) => asaasStatus.ToUpperInvariant() switch
{
    "PENDING" => ChargeStatus.Pending,
    "RECEIVED" => ChargeStatus.Received,
    "CONFIRMED" => ChargeStatus.Confirmed,
    "OVERDUE" => ChargeStatus.Overdue,
    "REFUNDED" => ChargeStatus.Refunded,
    "RECEIVED_IN_CASH" => ChargeStatus.Received,
    "REFUND_REQUESTED" => ChargeStatus.Refunded,
    "DELETED" => ChargeStatus.Canceled,
    _ => null
};

static async Task MigrateWithRetryAsync(FastPixDbContext db, ILogger logger, int maxAttempts = 10)
{
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            return;
        }
        catch (SqlException ex) when (IsTransientDbStartup(ex) && attempt < maxAttempts)
        {
            logger.LogWarning(ex, "Banco ainda indisponivel (tentativa {Attempt}/{Max}). Aguardando...", attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }

    // Se chegou aqui, a ultima tentativa falhou e a excecao sera propagada.
    await db.Database.MigrateAsync();
}

static bool IsTransientDbStartup(SqlException ex)
{
    // 4060: cannot open database requested
    // 18456: login failed (db not ready)
    // 53/233/258: conexao/timeout
    // 1801: database already exists (race no bootstrap)
    var transientNumbers = new HashSet<int> { 4060, 18456, 53, 233, 258, 1801 };
    return transientNumbers.Contains(ex.Number);
}

static string? TryGetIssuer(string token)
{
    try
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        return jwt.Issuer;
    }
    catch
    {
        return null;
    }
}

static IEnumerable<string> BuildValidIssuers(KeycloakSettings settings)
{
    var issuers = new List<string>();
    if (!string.IsNullOrWhiteSpace(settings.Authority))
    {
        issuers.Add(settings.Authority.Trim());
    }

    if (!string.IsNullOrWhiteSpace(settings.AdditionalIssuers))
    {
        issuers.AddRange(settings.AdditionalIssuers
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    return issuers.Distinct(StringComparer.OrdinalIgnoreCase);
}

static bool IsKeycloakIssuer(string issuer, KeycloakSettings settings)
{
    if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(settings.Authority))
    {
        return false;
    }

    if (issuer.StartsWith(settings.Authority, StringComparison.OrdinalIgnoreCase))
    {
        return true;
    }

    var realm = GetRealmFromAuthority(settings.Authority);
    return !string.IsNullOrWhiteSpace(realm) &&
           issuer.Contains($"/realms/{realm}", StringComparison.OrdinalIgnoreCase);
}

static string? GetRealmFromAuthority(string authority)
{
    var marker = "/realms/";
    var index = authority.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
    if (index < 0) return null;
    return authority[(index + marker.Length)..].TrimEnd('/');
}

static bool HasAccess(ClaimsPrincipal user, params string[] allowedScopes)
{
    var allowed = new HashSet<string>(allowedScopes, StringComparer.OrdinalIgnoreCase);

    foreach (var claim in user.Claims.Where(c => c.Type is "scope" or "scp"))
    {
        foreach (var scope in claim.Value.Split(' ', ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (allowed.Contains(scope))
            {
                return true;
            }
        }
    }

    foreach (var claim in user.Claims.Where(c => c.Type is ClaimTypes.Role or "roles"))
    {
        if (allowed.Contains(claim.Value))
        {
            return true;
        }
    }

    var realmAccess = user.Claims.FirstOrDefault(c => c.Type == "realm_access")?.Value;
    if (!string.IsNullOrWhiteSpace(realmAccess))
    {
        try
        {
            using var doc = JsonDocument.Parse(realmAccess);
            if (doc.RootElement.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array)
            {
                foreach (var role in roles.EnumerateArray())
                {
                    if (role.ValueKind == JsonValueKind.String && allowed.Contains(role.GetString() ?? string.Empty))
                    {
                        return true;
                    }
                }
            }
        }
        catch
        {
        }
    }

    var resourceAccess = user.Claims.FirstOrDefault(c => c.Type == "resource_access")?.Value;
    if (!string.IsNullOrWhiteSpace(resourceAccess))
    {
        try
        {
            using var doc = JsonDocument.Parse(resourceAccess);
            foreach (var resource in doc.RootElement.EnumerateObject())
            {
                if (resource.Value.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array)
                {
                    foreach (var role in roles.EnumerateArray())
                    {
                        if (role.ValueKind == JsonValueKind.String && allowed.Contains(role.GetString() ?? string.Empty))
                        {
                            return true;
                        }
                    }
                }
            }
        }
        catch
        {
        }
    }

    return false;
}

static Guid? GetSubscriberIdFromUser(ClaimsPrincipal user)
{
    // Tenta extrair subscriber ID de diferentes claims
    var subscriberIdClaim = user.FindFirstValue("subscriber_id")
        ?? user.FindFirstValue("sub")
        ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
    
    if (string.IsNullOrWhiteSpace(subscriberIdClaim))
        return null;
    
    if (Guid.TryParse(subscriberIdClaim, out var subscriberId))
        return subscriberId;
    
    return null;
}

public partial class Program { }

// Request para autenticação
public sealed record TokenRequest(string ClientId, string ClientSecret);
