using System.Text.Json.Serialization;

namespace FastPixBff.Models;

// Request/Response contracts usando records para eficiência e imutabilidade

public sealed record PixChargeRequest(
    string Name,
    string CpfCnpj,
    decimal Amount,
    string? Email = null,
    string? MobilePhone = null,
    string? Description = null,
    string? ExternalReference = null,
    DateOnly? DueDate = null);

public sealed record PixChargeResponse(
    string PaymentId,
    string Status,
    string CustomerId,
    string? EncodedImage,
    string? Payload,
    string? ExpirationDate,
    string? DueDate);

// Asaas API contracts
public sealed record AsaasCustomerRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("cpfCnpj")] string CpfCnpj,
    [property: JsonPropertyName("email")] string? Email = null,
    [property: JsonPropertyName("mobilePhone")] string? MobilePhone = null);

public sealed record AsaasCustomerResponse(
    [property: JsonPropertyName("id")] string Id);

public sealed record AsaasPaymentRequest(
    [property: JsonPropertyName("customer")] string Customer,
    [property: JsonPropertyName("value")] decimal Value,
    [property: JsonPropertyName("dueDate")] string DueDate,
    [property: JsonPropertyName("billingType")] string BillingType = "PIX",
    [property: JsonPropertyName("description")] string? Description = null,
    [property: JsonPropertyName("externalReference")] string? ExternalReference = null);

public sealed record AsaasPaymentResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("dueDate")] string? DueDate = null);

public sealed record AsaasPixQrCodeResponse(
    [property: JsonPropertyName("encodedImage")] string? EncodedImage = null,
    [property: JsonPropertyName("payload")] string? Payload = null,
    [property: JsonPropertyName("expirationDate")] string? ExpirationDate = null);

public sealed record AsaasWebhookEvent(
    [property: JsonPropertyName("event")] string Event,
    [property: JsonPropertyName("payment")] AsaasWebhookPayment? Payment = null);

public sealed record AsaasWebhookPayment(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("status")] string Status);

public sealed record OpenFinanceCapacityRequest(
    string DocumentId,
    decimal ClaimedAmount,
    string? Currency = "BRL",
    string? LinkId = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    string? Reference = null);

public sealed record OpenFinanceCapacityResponse(
    string Decision,
    bool IsSufficient,
    decimal ClaimedAmount,
    decimal AvailableAmount,
    string Currency,
    string Rationale,
    string Source,
    DateTime CheckedAt,
    string? LinkId = null);

// JSON Source Generator para evitar reflection em runtime
[JsonSerializable(typeof(PixChargeRequest))]
[JsonSerializable(typeof(PixChargeResponse))]
[JsonSerializable(typeof(AsaasCustomerRequest))]
[JsonSerializable(typeof(AsaasCustomerResponse))]
[JsonSerializable(typeof(AsaasPaymentRequest))]
[JsonSerializable(typeof(AsaasPaymentResponse))]
[JsonSerializable(typeof(AsaasPixQrCodeResponse))]
[JsonSerializable(typeof(AsaasWebhookEvent))]
[JsonSerializable(typeof(OpenFinanceCapacityRequest))]
[JsonSerializable(typeof(OpenFinanceCapacityResponse))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class AppJsonContext : JsonSerializerContext { }
