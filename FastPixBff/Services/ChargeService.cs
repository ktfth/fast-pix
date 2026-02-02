using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Services;

public interface IChargeService
{
    Task<Charge> CreateChargeAsync(PixChargeRequest request, string? clientId, string? ipAddress, CancellationToken ct = default);
    Task<Charge?> GetChargeByIdAsync(Guid id, CancellationToken ct = default);
    Task<Charge?> GetChargeByAsaasIdAsync(string asaasPaymentId, CancellationToken ct = default);
    Task<Charge?> GetChargeByExternalReferenceAsync(string externalReference, CancellationToken ct = default);
    Task<IReadOnlyList<Charge>> GetChargesBySubscriberAsync(Guid subscriberId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task UpdateChargeStatusAsync(string asaasPaymentId, ChargeStatus newStatus, string source, DateTime? paidAt = null, CancellationToken ct = default);
    Task<(IReadOnlyList<Charge> Items, int TotalCount)> ListChargesAsync(int page = 1, int pageSize = 20, ChargeStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);
    Task<ChargeStats> GetStatsAsync(CancellationToken ct = default);
}

public sealed record ChargeStats(
    int TotalToday,
    int PendingCount,
    int ReceivedCount,
    decimal TotalAmountToday,
    decimal TotalAmountReceived);

public sealed class ChargeService : IChargeService
{
    private readonly FastPixDbContext _db;
    private readonly IAsaasService _asaas;
    private readonly ILogger<ChargeService> _logger;

    public ChargeService(FastPixDbContext db, IAsaasService asaas, ILogger<ChargeService> logger)
    {
        _db = db;
        _asaas = asaas;
        _logger = logger;
    }

    public async Task<Charge> CreateChargeAsync(PixChargeRequest request, string? clientId, string? ipAddress, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // 1. Verificar idempotência primeiro (antes de qualquer operação pesada)
        if (!string.IsNullOrEmpty(request.ExternalReference))
        {
            var existing = await _db.Charges
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ExternalReference == request.ExternalReference, ct);

            if (existing != null)
            {
                _logger.LogInformation("Cobrança duplicada detectada. ExternalReference: {Ref}", request.ExternalReference);
                return existing;
            }
        }

        // 2. Buscar ou criar subscriber (sem SaveChanges ainda)
        var (subscriber, isNew) = await GetOrCreateSubscriberNoDeferredAsync(request, ipAddress, ct);

        // 3. Criar cobrança no Asaas (operações paralelas quando possível)
        var asaasCustomer = await _asaas.CreateCustomerAsync(
            new AsaasCustomerRequest(request.Name, request.CpfCnpj, request.Email, request.MobilePhone), ct);

        // Atualizar AsaasCustomerId se necessário
        if (subscriber.AsaasCustomerId != asaasCustomer.Id)
        {
            subscriber.AsaasCustomerId = asaasCustomer.Id;
            subscriber.UpdatedAt = now;
        }

        var dueDate = request.DueDate ?? DateOnly.FromDateTime(now.AddDays(1));

        var asaasPayment = await _asaas.CreatePaymentAsync(
            new AsaasPaymentRequest(
                asaasCustomer.Id,
                request.Amount,
                dueDate.ToString("yyyy-MM-dd"),
                "PIX",
                request.Description,
                request.ExternalReference), ct);

        var qrCode = await _asaas.GetPixQrCodeAsync(asaasPayment.Id, ct);

        // 4. Persistir tudo em uma única transação
        var charge = new Charge
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriber.Id,
            AsaasPaymentId = asaasPayment.Id,
            Amount = request.Amount,
            Status = ChargeStatus.Pending,
            DueDate = dueDate.ToDateTime(TimeOnly.MinValue),
            PixPayload = qrCode.Payload,
            PixEncodedImage = qrCode.EncodedImage,
            PixExpiresAt = ParseExpirationDate(qrCode.ExpirationDate),
            ExternalReference = request.ExternalReference,
            Description = request.Description,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedByClientId = clientId,
            OriginIpAddress = ipAddress
        };

        _db.Charges.Add(charge);

        // Salvar tudo de uma vez (subscriber novo + charge)
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Cobrança criada. ChargeId: {ChargeId}, AsaasId: {AsaasId}, SubscriberId: {SubscriberId}",
            charge.Id, charge.AsaasPaymentId, subscriber.Id);

        return charge;
    }

    public async Task<Charge?> GetChargeByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Charges
            .Include(c => c.Subscriber)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Charge?> GetChargeByAsaasIdAsync(string asaasPaymentId, CancellationToken ct = default)
    {
        return await _db.Charges
            .Include(c => c.Subscriber)
            .FirstOrDefaultAsync(c => c.AsaasPaymentId == asaasPaymentId, ct);
    }

    public async Task<Charge?> GetChargeByExternalReferenceAsync(string externalReference, CancellationToken ct = default)
    {
        return await _db.Charges
            .Include(c => c.Subscriber)
            .FirstOrDefaultAsync(c => c.ExternalReference == externalReference, ct);
    }

    public async Task<IReadOnlyList<Charge>> GetChargesBySubscriberAsync(Guid subscriberId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        return await _db.Charges
            .Where(c => c.SubscriberId == subscriberId)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    public async Task UpdateChargeStatusAsync(string asaasPaymentId, ChargeStatus newStatus, string source, DateTime? paidAt = null, CancellationToken ct = default)
    {
        var charge = await _db.Charges
            .FirstOrDefaultAsync(c => c.AsaasPaymentId == asaasPaymentId, ct);

        if (charge == null)
        {
            _logger.LogWarning("Cobrança não encontrada para atualização. AsaasId: {AsaasId}", asaasPaymentId);
            return;
        }

        var oldStatus = charge.Status;
        if (oldStatus == newStatus)
        {
            return; // Sem mudança
        }

        var now = DateTime.UtcNow;

        // Registrar histórico
        var history = new ChargeStatusHistory
        {
            Id = Guid.NewGuid(),
            ChargeId = charge.Id,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            ChangedAt = now,
            Source = source
        };

        charge.Status = newStatus;
        charge.UpdatedAt = now;

        if (paidAt.HasValue)
        {
            charge.PaidAt = paidAt;
        }
        else if (newStatus is ChargeStatus.Confirmed or ChargeStatus.Received)
        {
            charge.PaidAt = now;
        }

        _db.ChargeStatusHistory.Add(history);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Status atualizado. ChargeId: {ChargeId}, {From} -> {To}, Source: {Source}",
            charge.Id, oldStatus, newStatus, source);
    }

    private async Task<(Subscriber subscriber, bool isNew)> GetOrCreateSubscriberNoDeferredAsync(PixChargeRequest request, string? ipAddress, CancellationToken ct)
    {
        var cpfCnpjHash = Subscriber.HashCpfCnpj(request.CpfCnpj);
        var now = DateTime.UtcNow;

        var subscriber = await _db.Subscribers
            .FirstOrDefaultAsync(s => s.CpfCnpjHash == cpfCnpjHash, ct);

        if (subscriber != null)
        {
            // Atualizar dados se necessário (apenas campos não sensíveis ou com consentimento)
            var updated = false;

            if (subscriber.Name != request.Name)
            {
                subscriber.Name = request.Name;
                updated = true;
            }

            if (request.Email != null && subscriber.Email != request.Email)
            {
                subscriber.Email = request.Email;
                updated = true;
            }

            if (request.MobilePhone != null && subscriber.MobilePhone != request.MobilePhone)
            {
                subscriber.MobilePhone = request.MobilePhone;
                updated = true;
            }

            if (updated)
            {
                subscriber.UpdatedAt = now;
            }

            return (subscriber, false);
        }

        // Criar novo subscriber (sem SaveChanges - será salvo junto com a charge)
        subscriber = new Subscriber
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            CpfCnpj = request.CpfCnpj,
            CpfCnpjHash = cpfCnpjHash,
            Email = request.Email,
            MobilePhone = request.MobilePhone,
            CreatedAt = now,
            UpdatedAt = now,
            ConsentedAt = now,
            ConsentIpAddress = ipAddress
        };

        _db.Subscribers.Add(subscriber);

        _logger.LogInformation("Subscriber criado. Id: {Id}", subscriber.Id);

        return (subscriber, true);
    }

    public async Task<(IReadOnlyList<Charge> Items, int TotalCount)> ListChargesAsync(
        int page = 1,
        int pageSize = 20,
        ChargeStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var query = _db.Charges
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(c => c.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(c => c.CreatedAt <= toDate.Value.AddDays(1));

        // Count without join to keep it fast.
        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Include(c => c.Subscriber)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<ChargeStats> GetStatsAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var totalToday = await _db.Charges
            .AsNoTracking()
            .CountAsync(c => c.CreatedAt >= today && c.CreatedAt < tomorrow, ct);

        var totalAmountToday = await _db.Charges
            .AsNoTracking()
            .Where(c => c.CreatedAt >= today && c.CreatedAt < tomorrow)
            .Select(c => (decimal?)c.Amount)
            .SumAsync(ct) ?? 0m;

        var pendingCount = await _db.Charges
            .AsNoTracking()
            .CountAsync(c => c.Status == ChargeStatus.Pending, ct);

        var receivedCount = await _db.Charges
            .AsNoTracking()
            .CountAsync(c => c.Status == ChargeStatus.Received || c.Status == ChargeStatus.Confirmed, ct);

        var totalAmountReceived = await _db.Charges
            .AsNoTracking()
            .Where(c => c.Status == ChargeStatus.Received || c.Status == ChargeStatus.Confirmed)
            .Select(c => (decimal?)c.Amount)
            .SumAsync(ct) ?? 0m;

        return new ChargeStats(totalToday, pendingCount, receivedCount, totalAmountToday, totalAmountReceived);
    }

    private static DateTime? ParseExpirationDate(string? expirationDate)
    {
        if (string.IsNullOrEmpty(expirationDate))
            return null;

        if (DateTime.TryParse(expirationDate, out var date))
            return date;

        return null;
    }
}
