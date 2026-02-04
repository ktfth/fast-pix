using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Models;
using FluentAssertions;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class ConsultarCobrancaSteps
{
    private readonly ScenarioContext _scenarioContext;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private string? _paymentId;

    public ConsultarCobrancaSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [Given(@"que existe uma cobranca com id ""(.*)""")]
    public async Task GivenQueExisteUmaCobrancaComId(string paymentId)
    {
        // Create a charge so it exists in the database, then use the returned ID
        await CreateTestCharge();
        // If mock returns a different ID, use the one returned by CreateTestCharge
        _paymentId ??= paymentId;
    }

    [Given(@"que existe uma cobranca pendente")]
    public async Task GivenQueExisteUmaCobrancaPendente() => await CreateTestCharge();

    [Given(@"que eu criei uma cobranca Pix com sucesso")]
    public async Task GivenQueEuCrieiUmaCobrancaPixComSucesso() => await CreateTestCharge();

    [When(@"eu consulto a cobranca pelo id")]
    public async Task WhenEuConsultoACobrancaPeloId()
    {
        var client = _scenarioContext.Get<HttpClient>();
        var response = await client.GetAsync($"/api/charges/{_paymentId}");
        _scenarioContext.Set(response);

        var content = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrEmpty(content))
        {
            var json = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
            _scenarioContext.Set(json, "ResponseJson");
        }
    }

    [When(@"eu consulto a cobranca pelo id retornado")]
    public async Task WhenEuConsultoACobrancaPeloIdRetornado()
    {
        _paymentId = _scenarioContext.Get<string>("CreatedPaymentId");
        await WhenEuConsultoACobrancaPeloId();
    }

    [Then(@"a resposta deve conter os dados da cobranca")]
    public void ThenARespostaDeveConterOsDadosDaCobranca()
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        json.TryGetProperty("id", out _).Should().BeTrue();
        json.TryGetProperty("status", out _).Should().BeTrue();
    }

    private async Task CreateTestCharge()
    {
        var client = _scenarioContext.Get<HttpClient>();
        var request = new PixChargeRequest("Cliente Teste", "12345678901", 100.00m);
        var response = await client.PostAsJsonAsync("/api/charges/pix", request, _jsonOptions);
        var content = await response.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);

        if (json.TryGetProperty("paymentId", out var paymentIdProperty))
        {
            _paymentId = paymentIdProperty.GetString();
            _scenarioContext.Set(_paymentId!, "CreatedPaymentId");
        }
    }
}
