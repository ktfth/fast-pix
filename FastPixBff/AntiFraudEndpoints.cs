using FastPixBff.Entities;
using FastPixBff.Models;
using FastPixBff.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FastPixBff;

/// <summary>
/// Endpoints da API de Anti-Fraude Social.
/// Separados por permissões: membro (user-facing) e admin (internal).
/// </summary>
public static class AntiFraudEndpoints
{
    /// <summary>
    /// Registra todos os endpoints de anti-fraude.
    /// </summary>
    public static void MapAntiFraudEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/risk")
            .WithTags("Anti-Fraud");

        // ===== MEMBER-FACING ENDPOINTS (User) =====
        
        /// <summary>
        /// GET /api/risk/my-profile - Obtém perfil de risco do usuário.
        /// Retorna apenas informações semânticas, sem reason codes.
        /// </summary>
        group.MapGet("/my-profile", [Authorize] async (
            HttpContext context,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            var subscriberId = GetSubscriberId(context);
            if (subscriberId == Guid.Empty)
                return Results.Unauthorized();

            var profile = await riskService.GetCurrentProfileAsync(subscriberId, ct);
            
            if (profile == null)
                return Results.Ok(new RiskProfileResponse(
                    RiskLevel: "BAIXO",
                    Description: "Seu perfil está sendo avaliado. Retorne em breve.",
                    EvaluatedAt: DateTime.UtcNow,
                    NextReviewAt: DateTime.UtcNow.AddMinutes(5),
                    ActiveControls: new List<ActiveControlInfo>(),
                    RecommendedActions: new List<string>()
                ));

            return Results.Ok(profile);
        })
        .WithSummary("Obtém perfil de risco do usuário autenticado")
        .Produces<RiskProfileResponse>(200)
        .Produces(401);

        /// <summary>
        /// POST /api/risk/verify-capacity - Verifica capacidade financeira via Open Finance.
        /// </summary>
        group.MapPost("/verify-capacity", [Authorize] async (
            HttpContext context,
            [FromBody] VerifyCapacityRequest request,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            var subscriberId = GetSubscriberId(context);
            if (subscriberId == Guid.Empty)
                return Results.Unauthorized();

            var result = await riskService.VerifyCapacityAsync(
                subscriberId, 
                request.BelvoLinkId, 
                ct);

            return Results.Ok(result);
        })
        .WithSummary("Verifica capacidade financeira via Belvo Open Finance")
        .Produces<VerifyCapacityResponse>(200)
        .Produces(401);

        /// <summary>
        /// POST /api/risk/declare-claim - Declara informações de perfil.
        /// </summary>
        group.MapPost("/declare-claim", [Authorize] async (
            HttpContext context,
            [FromBody] DeclareClaimRequest request,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            var subscriberId = GetSubscriberId(context);
            if (subscriberId == Guid.Empty)
                return Results.Unauthorized();

            if (!Enum.TryParse<ClaimType>(request.Type, out var claimType))
                return Results.BadRequest("Tipo de declaração inválido");

            var result = await riskService.DeclareClaimAsync(
                subscriberId,
                claimType,
                request.Value,
                ct);

            return Results.Ok(result);
        })
        .WithSummary("Declara informações de perfil do usuário")
        .Produces<DeclareClaimResponse>(200)
        .Produces(400)
        .Produces(401);

        // ===== ADMIN-FACING ENDPOINTS (Internal) =====

        var adminGroup = app.MapGroup("/api/admin/risk")
            .WithTags("Anti-Fraud (Admin)")
            .RequireAuthorization("AdminPolicy");

        /// <summary>
        /// GET /api/admin/risk/profile/{subscriberId} - Obtém perfil completo com reason codes.
        /// </summary>
        adminGroup.MapGet("/profile/{subscriberId:guid}", async (
            Guid subscriberId,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            var profile = await riskService.GetAdminProfileAsync(subscriberId, ct);
            
            if (profile == null)
                return Results.NotFound(new { message = "Perfil de risco não encontrado" });

            return Results.Ok(profile);
        })
        .WithSummary("Obtém perfil de risco completo (com reason codes) - Admin only")
        .Produces<AdminRiskProfileResponse>(200)
        .Produces(404)
        .Produces(401);

        /// <summary>
        /// POST /api/admin/risk/reevaluate/{subscriberId} - Força reavaliação manual.
        /// </summary>
        adminGroup.MapPost("/reevaluate/{subscriberId:guid}", async (
            Guid subscriberId,
            [FromBody] ReevaluateRiskRequest request,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            var oldProfile = await riskService.GetAdminProfileAsync(subscriberId, ct);
            var oldLevel = oldProfile?.RiskLevel ?? "UNKNOWN";

            var newProfile = await riskService.TriggerReevaluationAsync(
                subscriberId,
                request.Reason,
                ct);

            return Results.Ok(new ReevaluateRiskResponse(
                Success: true,
                OldRiskLevel: oldLevel,
                NewRiskLevel: newProfile.Level.ToString(),
                EvaluationId: newProfile.Id
            ));
        })
        .WithSummary("Força reavaliação manual de risco - Admin only")
        .Produces<ReevaluateRiskResponse>(200)
        .Produces(401);

        /// <summary>
        /// GET /api/admin/risk/evaluations/{subscriberId} - Lista histórico de avaliações.
        /// </summary>
        adminGroup.MapGet("/evaluations/{subscriberId:guid}", async (
            Guid subscriberId,
            [FromQuery] int page,
            [FromQuery] int pageSize,
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            // Validate and sanitize pagination parameters
            var validatedPage = page > 0 ? page : 1;
            var validatedPageSize = pageSize > 0 && pageSize <= 100 ? pageSize : 20;
            
            var history = await riskService.GetEvaluationHistoryAsync(
                subscriberId,
                validatedPage,
                validatedPageSize,
                ct);

            return Results.Ok(history);
        })
        .WithSummary("Lista histórico de avaliações de risco - Admin only")
        .Produces<List<EvaluationHistoryItem>>(200)
        .Produces(401);

        /// <summary>
        /// GET /api/admin/risk/statistics - Estatísticas gerais de risco.
        /// </summary>
        adminGroup.MapGet("/statistics", async (
            [FromServices] RiskService riskService,
            CancellationToken ct) =>
        {
            // Implementação simplificada - pode ser expandida
            var stats = new RiskStatistics(
                TotalProfiles: 0,
                DistributionByLevel: new Dictionary<string, int>(),
                AverageConfidence: 0.85m,
                EvaluationsToday: 0,
                CriticalAlerts: 0
            );

            return Results.Ok(stats);
        })
        .WithSummary("Estatísticas gerais do sistema de risco - Admin only")
        .Produces<RiskStatistics>(200)
        .Produces(401);
    }

    /// <summary>
    /// Extrai subscriber ID do contexto (claim "sub" ou "subscriber_id").
    /// </summary>
    private static Guid GetSubscriberId(HttpContext context)
    {
        var subClaim = context.User.FindFirst("sub")?.Value
                       ?? context.User.FindFirst("subscriber_id")?.Value;

        if (Guid.TryParse(subClaim, out var subscriberId))
            return subscriberId;

        return Guid.Empty;
    }
}
