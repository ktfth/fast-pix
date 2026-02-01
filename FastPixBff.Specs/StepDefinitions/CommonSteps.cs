using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class CommonSteps
{
    private readonly ScenarioContext _scenarioContext;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public CommonSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [When(@"eu faco uma requisicao GET para ""(.*)""")]
    public async Task WhenEuFacoUmaRequisicaoGetPara(string endpoint)
    {
        var client = _scenarioContext.Get<HttpClient>();
        var response = await client.GetAsync(endpoint);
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
                // Not JSON, ignore
            }
        }
    }

    [Then(@"o status da resposta deve ser (.*)")]
    public void ThenOStatusDaRespostaDeveSer(int expectedStatusCode)
    {
        var response = _scenarioContext.Get<HttpResponseMessage>();
        ((int)response.StatusCode).Should().Be(expectedStatusCode);
    }

    [Then(@"a resposta deve conter o campo ""([^""]+)"" com valor ""([^""]+)""")]
    public void ThenARespostaDeveConterOCampoComValor(string field, string expectedValue)
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        json.TryGetProperty(field, out var property).Should().BeTrue($"O campo '{field}' deveria existir na resposta");
        property.GetString().Should().Be(expectedValue);
    }

    [Then(@"a resposta deve ter o campo ""([^""]+)""")]
    public void ThenARespostaDeveConterOCampo(string field)
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        json.TryGetProperty(field, out _).Should().BeTrue($"O campo '{field}' deveria existir na resposta");
    }

    [Then(@"a resposta deve conter um ""(.*)""")]
    public void ThenARespostaDeveConterUm(string field)
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");

        // Convert camelCase field name
        var camelCaseField = char.ToLowerInvariant(field[0]) + field[1..];

        json.TryGetProperty(camelCaseField, out var property).Should().BeTrue($"O campo '{camelCaseField}' deveria existir na resposta");
        property.GetString().Should().NotBeNullOrEmpty();
    }

    [Then(@"a resposta deve conter erro ""(.*)""")]
    public void ThenARespostaDeveConterErro(string expectedError)
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");

        // Suporta formato simples { error: "..." }
        if (json.TryGetProperty("error", out var errorProperty))
        {
            errorProperty.GetString().Should().Be(expectedError);
            return;
        }

        // Suporta formato ValidationProblem { errors: { field: ["..."] } }
        if (json.TryGetProperty("errors", out var errorsProperty))
        {
            var allErrors = errorsProperty.EnumerateObject()
                .SelectMany(p => p.Value.EnumerateArray().Select(e => e.GetString()))
                .ToList();
            allErrors.Should().Contain(expectedError);
            return;
        }

        throw new Exception("Resposta nao contem campo 'error' nem 'errors'");
    }

    [Then(@"o status do pagamento deve ser ""(.*)""")]
    public void ThenOStatusDoPagamentoDeveSer(string expectedStatus)
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        json.TryGetProperty("status", out var statusProperty).Should().BeTrue("A resposta deveria conter um campo 'status'");
        statusProperty.GetString().Should().Be(expectedStatus);
    }
}
