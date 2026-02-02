using System.Net.Http.Json;
using FastPixBff.Web.Models;

namespace FastPixBff.Web.Services;

public sealed class FastPixApiClient
{
    private readonly HttpClient _httpClient;

    public FastPixApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PixChargeResponse?> CreateChargeAsync(PixChargeRequest request, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/charges/pix", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PixChargeResponse>(ct);
    }

    public async Task<ChargeDetailsResponse?> GetChargeAsync(string id, CancellationToken ct = default)
    {
        return await _httpClient.GetFromJsonAsync<ChargeDetailsResponse>($"/api/charges/{id}", ct);
    }

    public async Task<ChargeListResponse?> ListChargesAsync(
        int page = 1,
        int pageSize = 20,
        string? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };

        if (!string.IsNullOrEmpty(status))
            queryParams.Add($"status={status}");

        if (fromDate.HasValue)
            queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");

        if (toDate.HasValue)
            queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");

        var query = string.Join("&", queryParams);
        return await _httpClient.GetFromJsonAsync<ChargeListResponse>($"/api/charges/list?{query}", ct);
    }

    public async Task<DashboardStats?> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        return await _httpClient.GetFromJsonAsync<DashboardStats>("/api/charges/stats", ct);
    }

    public async Task<List<ChargeListItem>?> GetRecentChargesAsync(int count = 10, CancellationToken ct = default)
    {
        var response = await ListChargesAsync(1, count, ct: ct);
        return response?.Items;
    }
}
