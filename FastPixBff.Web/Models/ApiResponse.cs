namespace FastPixBff.Web.Models;

public sealed record PixChargeRequest(
    string Name,
    string CpfCnpj,
    decimal Amount,
    string? Email = null,
    string? MobilePhone = null,
    string? Description = null,
    string? ExternalReference = null,
    string? DueDate = null);

public sealed record PixChargeResponse(
    string PaymentId,
    string Status,
    string CustomerId,
    string? EncodedImage,
    string? Payload,
    string? ExpirationDate,
    string? DueDate);

public sealed record ChargeDetailsResponse(
    string Id,
    string? AsaasPaymentId,
    string Status,
    decimal Amount,
    string DueDate,
    string? PaidAt,
    string CreatedAt,
    SubscriberInfo Subscriber);

public sealed record SubscriberInfo(
    Guid Id,
    string Name,
    string CpfCnpj,
    string? Email);

public sealed record ChargeListResponse(
    List<ChargeListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record ChargeListItem(
    string Id,
    string? AsaasPaymentId,
    string Status,
    decimal Amount,
    string DueDate,
    string? PaidAt,
    string CreatedAt,
    string SubscriberName);

public sealed record DashboardStats(
    int TotalToday,
    int PendingCount,
    int ReceivedCount,
    decimal TotalAmountToday,
    decimal TotalAmountReceived);
