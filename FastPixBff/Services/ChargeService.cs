using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Services;

/// <summary>
/// Interface para serviço de gerenciamento de cobranças.
/// Fornece métodos para criar, consultar e atualizar cobranças PIX.
/// </summary>
public interface IChargeService
{
    /// <summary>
    /// Cria uma nova cobrança PIX no sistema.
    /// Verifica idempotência, cria/busca subscriber e integra com Asaas.
    /// </summary>
    /// <param name="request">Dados da cobrança (pagador, valor, descrição).</param>
    /// <param name="clientId">ID do cliente da API que está criando a cobrança.</param>
    /// <param name="ipAddress">Endereço IP de origem da requisição.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Cobrança criada com todos os dados incluindo QR Code PIX.</returns>
    /// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
    Task<Charge> CreateChargeAsync(PixChargeRequest request, string? clientId, string? ipAddress, CancellationToken ct = default);

    /// <summary>
    /// Busca uma cobrança pelo seu ID interno (GUID).
    /// </summary>
    /// <param name="id">ID da cobrança.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Cobrança encontrada ou null se não existir.</returns>
    Task<Charge?> GetChargeByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Busca uma cobrança pelo ID do pagamento na Asaas.
    /// </summary>
    /// <param name="asaasPaymentId">ID do payment na API Asaas.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Cobrança encontrada ou null se não existir.</returns>
    Task<Charge?> GetChargeByAsaasIdAsync(string asaasPaymentId, CancellationToken ct = default);

    /// <summary>
    /// Busca uma cobrança pela referência externa fornecida na criação.
    /// Utilizado para verificar idempotência.
    /// </summary>
    /// <param name="externalReference">Referência externa única.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Cobrança encontrada ou null se não existir.</returns>
    Task<Charge?> GetChargeByExternalReferenceAsync(string externalReference, CancellationToken ct = default);

    /// <summary>
    /// Lista cobranças de um assinante específico com paginação.
    /// </summary>
    /// <param name="subscriberId">ID do assinante.</param>
    /// <param name="page">Número da página (padrão: 1).</param>
    /// <param name="pageSize">Tamanho da página (padrão: 20).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Lista de cobranças do assinante.</returns>
    Task<IReadOnlyList<Charge>> GetChargesBySubscriberAsync(Guid subscriberId, int page = 1, int pageSize = 20, CancellationToken ct = default);

    /// <summary>
    /// Atualiza o status de uma cobrança baseado em notificação webhook ou consulta.
    /// </summary>
    /// <param name="asaasPaymentId">ID do payment na Asaas.</param>
    /// <param name="newStatus">Novo status da cobrança.</param>
    /// <param name="source">Origem da atualização (webhook, polling, etc).</param>
    /// <param name="paidAt">Data/hora do pagamento (se aplicável).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <exception cref="InvalidOperationException">Quando cobrança não é encontrada.</exception>
    Task UpdateChargeStatusAsync(string asaasPaymentId, ChargeStatus newStatus, string source, DateTime? paidAt = null, CancellationToken ct = default);

    /// <summary>
    /// Lista cobranças com paginação e filtros opcionais.
    /// </summary>
    /// <param name="page">Número da página (padrão: 1).</param>
    /// <param name="pageSize">Tamanho da página (padrão: 20).</param>
    /// <param name="status">Filtro por status (opcional).</param>
    /// <param name="fromDate">Data inicial para filtro (opcional).</param>
    /// <param name="toDate">Data final para filtro (opcional).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Tupla com lista de cobranças e contagem total.</returns>
    Task<(IReadOnlyList<Charge> Items, int TotalCount)> ListChargesAsync(int page = 1, int pageSize = 20, ChargeStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);

    /// <summary>
    /// Obtém estatísticas das cobranças do dia atual.
    /// </summary>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Estatísticas com contagens e valores totais.</returns>
    Task<ChargeStats> GetStatsAsync(CancellationToken ct = default);
}

/// <summary>
/// Estatísticas de cobranças do dia.
/// </summary>
/// <param name="TotalToday">Total de cobranças criadas hoje.</param>
/// <param name="PendingCount">Quantidade de cobranças pendentes.</param>
/// <param name="ReceivedCount">Quantidade de cobranças recebidas/pagas.</param>
/// <param name="TotalAmountToday">Valor total cobrado hoje.</param>
/// <param name="TotalAmountReceived">Valor total recebido hoje.</param>
public sealed record ChargeStats(
    int TotalToday,
    int PendingCount,
    int ReceivedCount,
    decimal TotalAmountToday,
    decimal TotalAmountReceived);

/// <summary>
/// Implementação do serviço de gerenciamento de cobranças.
/// Coordena operações entre banco de dados e API da Asaas.
/// </summary>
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
