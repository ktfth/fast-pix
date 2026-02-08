using System.Text.Json.Serialization;
using FastPixBff.Entities;

namespace FastPixBff.Models;

// ========== Member-Facing API Contracts ==========

/// <summary>
/// Response contendo o perfil de risco do usuário (sem dados sensíveis).
/// </summary>
public sealed record RiskProfileResponse(
    [property: JsonPropertyName("riskLevel")] string RiskLevel,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("evaluatedAt")] DateTime EvaluatedAt,
    [property: JsonPropertyName("nextReviewAt")] DateTime NextReviewAt,
    [property: JsonPropertyName("activeControls")] List<ActiveControlInfo> ActiveControls,
    [property: JsonPropertyName("recommendedActions")] List<string> RecommendedActions);

/// <summary>
/// Informações de controle ativo (user-facing).
/// </summary>
public sealed record ActiveControlInfo(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("description")] string Description);

/// <summary>
/// Request para verificar capacidade financeira via Open Finance.
/// </summary>
public sealed record VerifyCapacityRequest(
    [property: JsonPropertyName("belvoLinkId")] string BelvoLinkId);

/// <summary>
/// Response da verificação de capacidade.
/// </summary>
public sealed record VerifyCapacityResponse(
    [property: JsonPropertyName("verified")] bool Verified,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("newRiskLevel")] string? NewRiskLevel = null,
    [property: JsonPropertyName("validUntil")] DateTime? ValidUntil = null);

/// <summary>
/// Request para declarar informações de perfil.
/// </summary>
public sealed record DeclareClaimRequest(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("value")] Dictionary<string, object> Value);

/// <summary>
/// Response da declaração.
/// </summary>
public sealed record DeclareClaimResponse(
    [property: JsonPropertyName("claimId")] Guid ClaimId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("message")] string Message);

// ========== Admin-Facing API Contracts ==========

/// <summary>
/// Response completo de perfil de risco para admin (com reason codes).
/// </summary>
public sealed record AdminRiskProfileResponse(
    [property: JsonPropertyName("subscriberId")] Guid SubscriberId,
    [property: JsonPropertyName("riskLevel")] string RiskLevel,
    [property: JsonPropertyName("confidenceScore")] decimal ConfidenceScore,
    [property: JsonPropertyName("evaluatedAt")] DateTime EvaluatedAt,
    [property: JsonPropertyName("expiresAt")] DateTime ExpiresAt,
    [property: JsonPropertyName("policyVersion")] int PolicyVersion,
    [property: JsonPropertyName("reasonCodes")] List<string> ReasonCodes,
    [property: JsonPropertyName("activeControls")] List<AdminControlInfo> ActiveControls,
    [property: JsonPropertyName("evaluationTrace")] EvaluationTrace EvaluationTrace);

/// <summary>
/// Informações de controle para admin (detalhado).
/// </summary>
public sealed record AdminControlInfo(
    [property: JsonPropertyName("controlId")] string ControlId,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("parameters")] Dictionary<string, object> Parameters,
    [property: JsonPropertyName("appliedAt")] DateTime AppliedAt);

/// <summary>
/// Trace da avaliação (para debugging/auditoria).
/// </summary>
public sealed record EvaluationTrace(
    [property: JsonPropertyName("claimsEvaluated")] int ClaimsEvaluated,
    [property: JsonPropertyName("signalsEvaluated")] int SignalsEvaluated,
    [property: JsonPropertyName("triggeredRules")] List<string> TriggeredRules);

/// <summary>
/// Request para forçar reavaliação manual.
/// </summary>
public sealed record ReevaluateRiskRequest(
    [property: JsonPropertyName("reason")] string Reason);

/// <summary>
/// Response da reavaliação.
/// </summary>
public sealed record ReevaluateRiskResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("oldRiskLevel")] string OldRiskLevel,
    [property: JsonPropertyName("newRiskLevel")] string NewRiskLevel,
    [property: JsonPropertyName("evaluationId")] Guid EvaluationId);

/// <summary>
/// Item do histórico de avaliações.
/// </summary>
public sealed record EvaluationHistoryItem(
    [property: JsonPropertyName("evaluationId")] Guid EvaluationId,
    [property: JsonPropertyName("evaluatedAt")] DateTime EvaluatedAt,
    [property: JsonPropertyName("riskLevel")] string RiskLevel,
    [property: JsonPropertyName("triggerReason")] string TriggerReason,
    [property: JsonPropertyName("reasonCodes")] List<string> ReasonCodes,
    [property: JsonPropertyName("policyVersion")] int PolicyVersion);

// ========== Internal Service Contracts ==========

/// <summary>
/// Input para avaliação de risco.
/// </summary>
public sealed record RiskEvaluationInput(
    Guid SubscriberId,
    List<Claim> Claims,
    List<Signal> Signals,
    RiskProfile? CurrentRiskProfile,
    string? TriggerEvent);

/// <summary>
/// Output da avaliação de risco.
/// </summary>
public sealed record RiskEvaluationOutput(
    RiskProfile RiskProfile,
    List<string> TriggeredReasonCodes,
    List<ProgressiveControlDto> AppliedControls,
    DateTime NextEvaluationAt);

/// <summary>
/// DTO de controle progressivo.
/// </summary>
public sealed record ProgressiveControlDto(
    string ControlId,
    string Type,
    string Description,
    Dictionary<string, object> Parameters);

/// <summary>
/// Configuração de política de risco.
/// </summary>
public sealed record PolicyConfiguration(
    int Version,
    Dictionary<string, decimal> ReasonCodeWeights,
    Dictionary<string, int> ExpirationDays,
    decimal ConfidenceThreshold,
    HysteresisConfiguration Hysteresis);

/// <summary>
/// Configuração de histerese.
/// </summary>
public sealed record HysteresisConfiguration(
    int MinDaysBetweenLevelChange,
    decimal UpliftThreshold,
    decimal DowngradeThreshold);

/// <summary>
/// Estatísticas de risco (para admin dashboard).
/// </summary>
public sealed record RiskStatistics(
    [property: JsonPropertyName("totalProfiles")] int TotalProfiles,
    [property: JsonPropertyName("distributionByLevel")] Dictionary<string, int> DistributionByLevel,
    [property: JsonPropertyName("averageConfidence")] decimal AverageConfidence,
    [property: JsonPropertyName("evaluationsToday")] int EvaluationsToday,
    [property: JsonPropertyName("criticalAlerts")] int CriticalAlerts);
