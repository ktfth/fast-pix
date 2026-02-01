using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Models;
using FluentAssertions;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class CriarCobrancaPixSteps
{
    private readonly ScenarioContext _scenarioContext;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private string _name = string.Empty;
    private string _cpfCnpj = string.Empty;
    private string? _email;
    private string? _mobilePhone;
    private decimal _amount;
    private string? _description;
    private string? _externalReference;
    private DateOnly? _dueDate;

    public CriarCobrancaPixSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [Given(@"que o servico Asaas esta disponivel")]
    public void GivenQueOServicoAsaasEstaDisponivel() { }

    [Given(@"que eu tenho os seguintes dados do cliente:")]
    public void GivenQueEuTenhoOsSeguintesDadosDoCliente(Table table)
    {
        var data = table.Rows.ToDictionary(r => r["Campo"], r => r["Valor"]);
        _name = data.GetValueOrDefault("name", string.Empty) ?? string.Empty;
        _cpfCnpj = data.GetValueOrDefault("cpfCnpj", string.Empty) ?? string.Empty;
        _email = data.GetValueOrDefault("email");
        _mobilePhone = data.GetValueOrDefault("mobilePhone");
    }

    [Given(@"o valor da cobranca e (.*)")]
    public void GivenOValorDaCobrancaE(decimal amount) => _amount = amount;

    [Given(@"a descricao e ""(.*)""")]
    public void GivenADescricaoE(string description) => _description = description;

    [Given(@"a data de vencimento e daqui a (.*) dias")]
    public void GivenADataDeVencimentoEDaquiADias(int days)
    {
        _dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(days));
        _scenarioContext.Set(_dueDate.Value, "ExpectedDueDate");
    }

    [Given(@"a referencia externa e ""(.*)""")]
    public void GivenAReferenciaExternaE(string externalReference) => _externalReference = externalReference;

    [When(@"eu envio a requisicao para criar a cobranca Pix")]
    public async Task WhenEuEnvioARequisicaoParaCriarACobrancaPix()
    {
        var client = _scenarioContext.Get<HttpClient>();
        var request = new PixChargeRequest(_name, _cpfCnpj, _amount, _email, _mobilePhone, _description, _externalReference, _dueDate);

        var response = await client.PostAsJsonAsync("/api/charges/pix", request, _jsonOptions);
        _scenarioContext.Set(response);

        var content = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrEmpty(content))
        {
            try
            {
                var json = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
                _scenarioContext.Set(json, "ResponseJson");

                if (json.TryGetProperty("paymentId", out var paymentIdProperty))
                    _scenarioContext.Set(paymentIdProperty.GetString()!, "CreatedPaymentId");
            }
            catch { }
        }
    }

    [Then(@"a resposta deve conter a data de vencimento correta")]
    public void ThenARespostaDeveConterADataDeVencimentoCorreta()
    {
        var json = _scenarioContext.Get<JsonElement>("ResponseJson");
        var expectedDueDate = _scenarioContext.Get<DateOnly>("ExpectedDueDate");
        json.TryGetProperty("dueDate", out var dueDateProperty).Should().BeTrue();
        dueDateProperty.GetString().Should().Contain(expectedDueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }
}
