using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FastPixBff.Models;
using FastPixBff.Specs.Drivers;
using FluentAssertions;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class WebhookSteps
{
    private readonly ScenarioContext _scenarioContext;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private string? _webhookEvent;
    private string? _paymentId;
    private string? _requestToken;

    public WebhookSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [Given(@"que o webhook esta configurado sem token de autenticacao")]
    public async Task GivenQueOWebhookEstaConfiguradoSemTokenDeAutenticacao()
    {
        await RecreateFactoryWithWebhookToken(null);
    }

    [Given(@"que o webhook esta configurado com token ""(.*)""")]
    public async Task GivenQueOWebhookEstaConfiguradoComToken(string token)
    {
        await RecreateFactoryWithWebhookToken(token);
    }

    [When(@"eu recebo uma notificacao de webhook com evento ""(.*)""")]
    public void WhenEuReceboUmaNotificacaoDeWebhookComEvento(string eventType)
    {
        _webhookEvent = eventType;
        _paymentId ??= "pay_test_123";
    }

    [When(@"o pagamento tem id ""(.*)""")]
    public async Task WhenOPagamentoTemId(string paymentId)
    {
        _paymentId = paymentId;
        await SendWebhookRequest();
    }

    [When(@"eu recebo uma notificacao de webhook sem o header de autenticacao")]
    public async Task WhenEuReceboUmaNotificacaoDeWebhookSemOHeaderDeAutenticacao()
    {
        _webhookEvent = "PAYMENT_CONFIRMED";
        _paymentId = "pay_test_123";
        _requestToken = null;
        await SendWebhookRequest();
    }

    [When(@"eu recebo uma notificacao de webhook com token ""(.*)""")]
    public async Task WhenEuReceboUmaNotificacaoDeWebhookComToken(string token)
    {
        _requestToken = token;
        _webhookEvent ??= "PAYMENT_CONFIRMED";
        _paymentId ??= "pay_test_123";
        await SendWebhookRequest();
    }

    [When(@"o evento e ""(.*)""")]
    public async Task WhenOEventoE(string eventType)
    {
        _webhookEvent = eventType;
        _paymentId ??= "pay_test_123";
        await SendWebhookRequest();
    }

    [When(@"eu recebo uma notificacao de webhook com payload invalido")]
    public async Task WhenEuReceboUmaNotificacaoDeWebhookComPayloadInvalido()
    {
        var client = _scenarioContext.Get<HttpClient>();
        var content = new StringContent("invalid json", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/webhooks/asaas", content);
        _scenarioContext.Set(response);

        var responseContent = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrEmpty(responseContent))
        {
            try
            {
                var json = JsonSerializer.Deserialize<JsonElement>(responseContent, _jsonOptions);
                _scenarioContext.Set(json, "ResponseJson");
            }
            catch
            {
                // Not JSON
            }
        }
    }

    [Then(@"a resposta deve confirmar o recebimento")]
    public void ThenARespostaDeveConfirmarORecebimento()
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        json.TryGetProperty("received", out var receivedProperty).Should().BeTrue();
        receivedProperty.GetBoolean().Should().BeTrue();
    }

    private async Task RecreateFactoryWithWebhookToken(string? token)
    {
        // Dispose existing factory and client
        if (_scenarioContext.TryGetValue<FastPixWebApplicationFactory>(out var existingFactory))
        {
            existingFactory.Dispose();
        }

        if (_scenarioContext.TryGetValue<HttpClient>(out var existingClient))
        {
            existingClient.Dispose();
        }

        // Create new factory with specific webhook token
        var factory = new FastPixWebApplicationFactory
        {
            WebhookToken = token
        };

        var client = factory.CreateClient();

        // Authenticate for endpoints that require JWT
        var tokenResponse = await client.PostAsJsonAsync("/auth/token", new
        {
            clientId = "dev-client",
            clientSecret = "dev-client-secret"
        });

        if (tokenResponse.IsSuccessStatusCode)
        {
            var json = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
            if (json.TryGetProperty("accessToken", out var tokenProp))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenProp.GetString());
            }
        }

        _scenarioContext.Set(factory);
        _scenarioContext.Set(client);
    }

    private async Task SendWebhookRequest()
    {
        var client = _scenarioContext.Get<HttpClient>();

        var payload = new AsaasWebhookEvent(
            _webhookEvent ?? "PAYMENT_CONFIRMED",
            new AsaasWebhookPayment(_paymentId ?? "pay_test_123", "CONFIRMED"));

        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/asaas")
        {
            Content = JsonContent.Create(payload, options: _jsonOptions)
        };

        if (!string.IsNullOrEmpty(_requestToken))
        {
            request.Headers.Add("asaas-access-token", _requestToken);
        }

        var response = await client.SendAsync(request);
        _scenarioContext.Set(response);

        var content = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrEmpty(content))
        {
            try
            {
                var json = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
                _scenarioContext.Set(json, "ResponseJson");
            }
            catch
            {
                // Not JSON
            }
        }
    }
}
