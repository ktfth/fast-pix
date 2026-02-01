using System.Collections.Concurrent;
using System.Globalization;
using FastPixBff.Models;

namespace FastPixBff.Services;

public class MockAsaasService : IAsaasService
{
    private readonly ConcurrentDictionary<string, AsaasPaymentResponse> _payments = new();
    private int _counter;

    public virtual string WebhookToken => "";

    public Task<AsaasCustomerResponse> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken ct = default)
        => Task.FromResult(new AsaasCustomerResponse($"cus_mock_{NextId()}"));

    public Task<AsaasPaymentResponse> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken ct = default)
    {
        var id = $"pay_mock_{NextId()}";
        var payment = new AsaasPaymentResponse(id, "PENDING", request.DueDate);
        _payments[id] = payment;
        return Task.FromResult(payment);
    }

    public Task<AsaasPaymentResponse> GetPaymentAsync(string paymentId, CancellationToken ct = default)
        => Task.FromResult(_payments.GetValueOrDefault(paymentId)
            ?? new AsaasPaymentResponse(paymentId, "PENDING", DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

    public Task<AsaasPixQrCodeResponse> GetPixQrCodeAsync(string paymentId, CancellationToken ct = default)
        => Task.FromResult(new AsaasPixQrCodeResponse(
            MockQrCode,
            $"00020126580014br.gov.bcb.pix0136mock-{paymentId}@pix.com5204000053039865404100.005802BR6008BRASILIA62070503***6304ABCD",
            DateTime.UtcNow.AddHours(24).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)));

    private string NextId() => Interlocked.Increment(ref _counter).ToString("D6");

    private const string MockQrCode = "iVBORw0KGgoAAAANSUhEUgAAAAoAAAAKCAYAAACNMs+9AAAAFUlEQVR42mNk+M9Qz0AEYBxVSF+FABJADq/P7PbZAAAAAElFTkSuQmCC";
}
