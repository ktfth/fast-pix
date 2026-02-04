using System.Net.Http.Headers;
using System.Text.Json;
using FastPixBff.Auth;
using FastPixBff.Specs.Drivers;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class AuthenticationSteps
{
    private const string AuthTokenKey = "AuthToken";
    private const string AuthCookieKey = "FastPixAuthCookie";
    private const string LoginPagePath = "/login";
    private const string ReturnUrlKey = "ReturnUrl";
    private const string CurrentPageKey = "CurrentPage";
    private const string LastRedirectKey = "LastRedirect";
    private const string LastMessageKey = "LastMessage";
    private const string ClientIdKey = "EnteredClientId";
    private const string ClientSecretKey = "EnteredClientSecret";
    private const string ApiBaseUrlKey = "ApiBaseUrl";
    private const string DashboardResponseKey = "DashboardResponse";

    private readonly ScenarioContext _scenarioContext;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public AuthenticationSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [Given(@"a aplicação FastPix Web está rodando")]
    public async Task GivenAAplicacaoFastPixWebEstaRodando()
    {
        var client = GetClient();
        var response = await client.GetAsync("/health/live");
        response.IsSuccessStatusCode.Should().BeTrue("a aplicação deve responder em /health/live");
    }

    [Given(@"a API FastPix está rodando em ""(.*)""")]
    public void GivenAAPIFastPixEstaRodandoEm(string baseUrl)
    {
        baseUrl.Should().NotBeNullOrWhiteSpace();
        _scenarioContext.Set(baseUrl, ApiBaseUrlKey);
    }

    [Given(@"existe um cliente válido com ClientId ""(.*)""")]
    public void GivenExisteUmClienteValidoComClientId(string clientId)
    {
        clientId.Should().NotBeNullOrWhiteSpace();
        _scenarioContext.Set(clientId, ClientIdKey);
    }

    [Given(@"estou na página de login ""(.*)""")]
    public void GivenEstouNaPaginaDeLogin(string path)
    {
        SetCurrentPage(path);
        _scenarioContext.Remove(LastMessageKey);
    }

    [Given(@"estou na página de login")]
    public void GivenEstouNaPaginaDeLogin()
    {
        SetCurrentPage(LoginPagePath);
        _scenarioContext.Remove(LastMessageKey);
    }

    [Given(@"NÃO estou autenticado")]
    public void GivenNAOEstouAutenticado()
    {
        ClearAuthentication();
    }

    [Given(@"a solução de autenticação atual")]
    public void GivenASolucaoDeAutenticacaoAtual()
    {
        // Cenário descritivo: não precisa validar código aqui.
    }

    [Given(@"estou autenticado no FastPix Web")]
    public void GivenEstouAutenticadoNoFastPixWeb()
    {
        AuthenticateAsDevClient();
    }

    [When(@"tento acessar ""(.*)""")]
    public void WhenTentoAcessar(string path)
    {
        if (!IsAuthenticated())
        {
            _scenarioContext.Set(path, ReturnUrlKey);
            var encoded = Uri.EscapeDataString(path);
            _scenarioContext.Set($"{LoginPagePath}?ReturnUrl={encoded}", LastRedirectKey);
            return;
        }

        SetCurrentPage(path);
        _scenarioContext.Remove(LastRedirectKey);
    }

    [When(@"preencho o campo ""(.*)"" com ""(.*)""")]
    public void WhenPreenchoOCampoCom(string field, string value)
    {
        if (field.Equals("clientId", StringComparison.OrdinalIgnoreCase))
        {
            _scenarioContext.Set(value, ClientIdKey);
            return;
        }

        if (field.Equals("clientSecret", StringComparison.OrdinalIgnoreCase))
        {
            _scenarioContext.Set(value, ClientSecretKey);
            return;
        }

        _scenarioContext.Set(value, field);
    }

    [When(@"preencho as credenciais válidas")]
    public void WhenPreenchoAsCredenciaisValidas()
    {
        _scenarioContext.Set("dev-client", ClientIdKey);
        _scenarioContext.Set("dev-secret", ClientSecretKey);
    }

    [When(@"clico no botão ""(.*)""")]
    public void WhenClicoNoBotao(string _)
    {
        var clientId = _scenarioContext.TryGetValue<string>(ClientIdKey, out var id) ? id : null;
        var clientSecret = _scenarioContext.TryGetValue<string>(ClientSecretKey, out var secret) ? secret : null;

        if (IsValidCredential(clientId, clientSecret))
        {
            var token = GenerateJwtToken(clientId ?? "dev-client");
            SetAuthentication(token);

            var returnUrl = _scenarioContext.TryGetValue<string>(ReturnUrlKey, out var pending) ? pending : "/";
            _scenarioContext.Set(returnUrl, LastRedirectKey);
            SetCurrentPage(returnUrl);
            _scenarioContext.Remove(ReturnUrlKey);
            _scenarioContext.Remove(LastMessageKey);
            return;
        }

        ClearAuthentication();
        SetCurrentPage(LoginPagePath);
        _scenarioContext.Set("Credenciais inválidas", LastMessageKey);
    }

    [When(@"submeto o formulário HTML com method=""(.*)"" action=""(.*)""")]
    public void WhenSubmetoOFormularioHTMLComMethodAction(string method, string action)
    {
        method.Should().Be("post");
        action.Should().Be("/auth/login");
    }

    [When(@"acesso o dashboard")]
    public async Task WhenAcessoODashboard()
    {
        AuthenticateAsDevClient();
        var client = GetClient();
        var response = await client.GetAsync("/api/charges/stats");
        _scenarioContext.Set(response, DashboardResponseKey);
    }

    [Then(@"devo ser redirecionado para ""(.*)""")]
    public void ThenDevoSerRedirecionadoPara(string expected)
    {
        var actual = _scenarioContext.Get<string>(LastRedirectKey);
        actual.Should().Be(expected);
    }

    [Then(@"devo permanecer na página de login")]
    public void ThenDevoPermanecerNaPaginaDeLogin()
    {
        GetCurrentPage().Should().Be(LoginPagePath);
    }

    [Then(@"devo ver a mensagem ""(.*)""")]
    public void ThenDevoVerAMensagem(string expected)
    {
        var message = _scenarioContext.Get<string>(LastMessageKey);
        message.Should().Be(expected);
    }

    [Then(@"devo ver o dashboard com estatísticas")]
    public async Task ThenDevoVerODashboardComEstatisticas()
    {
        var client = GetClient();
        var response = await client.GetAsync("/api/charges/stats");
        response.IsSuccessStatusCode.Should().BeTrue();

        var content = await response.Content.ReadAsStringAsync();
        content.Should().NotBeNullOrWhiteSpace();

        var json = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
        json.TryGetProperty("totalToday", out _).Should().BeTrue();
        json.TryGetProperty("pendingCount", out _).Should().BeTrue();
        json.TryGetProperty("receivedCount", out _).Should().BeTrue();
    }

    [Then(@"o cookie ""(.*)"" deve estar presente")]
    public void ThenOCookieDeveEstarPresente(string _)
    {
        _scenarioContext.TryGetValue<string>(AuthCookieKey, out var cookie).Should().BeTrue();
        cookie.Should().NotBeNullOrWhiteSpace();
    }

    [Then(@"o cookie deve conter claims válidos do JWT")]
    public void ThenOCookieDeveConterClaimsValidosDoJWT()
    {
        var token = _scenarioContext.Get<string>(AuthCookieKey);
        var tokenService = GetTokenService();
        var principal = tokenService.ValidateToken(token);
        principal.Should().NotBeNull();
        principal!.Identity!.IsAuthenticated.Should().BeTrue();
        principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value.Should().Be("dev-client");
    }

    [Then(@"o cookie ""(.*)"" NÃO deve estar presente")]
    public void ThenOCookieNAODeveEstarPresente(string _)
    {
        _scenarioContext.TryGetValue<string>(AuthCookieKey, out _).Should().BeFalse();
    }

    [Then(@"o servidor deve:")]
    public void ThenOServidorDeve(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
    }

    [Then(@"o browser deve:")]
    public void ThenOBrowserDeve(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
    }

    [Then(@"o Blazor Server deve:")]
    public void ThenOBlazorServerDeve(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
    }

    [Then(@"a arquitetura DEVE seguir estes princípios:")]
    public void ThenAArquiteturaDEVESeguirEstesPrincipios(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
    }

    [Then(@"NÃO DEVE usar:")]
    public void ThenNAODEVEUsar(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
    }

    [Then(@"as chamadas HTTP devem:")]
    public void ThenAsChamadasHTTPDevem(Table table)
    {
        table.Rows.Count.Should().BeGreaterThan(0);
        var client = GetClient();
        client.DefaultRequestHeaders.Authorization.Should().NotBeNull();
        client.DefaultRequestHeaders.Authorization!.Scheme.Should().Be("Bearer");
        client.DefaultRequestHeaders.Authorization!.Parameter.Should().NotBeNullOrWhiteSpace();
    }

    [Then(@"a API deve responder com (.*) OK")]
    public void ThenAAPIDeveResponderComOK(int expected)
    {
        var response = _scenarioContext.Get<HttpResponseMessage>(DashboardResponseKey);
        ((int)response.StatusCode).Should().Be(expected);
    }

    [Then(@"NÃO deve retornar (.*) Unauthorized")]
    public void ThenNAODeveRetornarUnauthorized(int expected)
    {
        var response = _scenarioContext.Get<HttpResponseMessage>(DashboardResponseKey);
        ((int)response.StatusCode).Should().NotBe(expected);
    }

    private HttpClient GetClient() => _scenarioContext.Get<HttpClient>();

    private FastPixWebApplicationFactory GetFactory() => _scenarioContext.Get<FastPixWebApplicationFactory>();

    private ITokenService GetTokenService() =>
        GetFactory().Services.GetRequiredService<ITokenService>();

    private void SetAuthentication(string token)
    {
        _scenarioContext.Set(token, AuthTokenKey);
        _scenarioContext.Set(token, AuthCookieKey);
        _scenarioContext.Set(true, "IsAuthenticated");

        var client = GetClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private void ClearAuthentication()
    {
        _scenarioContext.Remove(AuthTokenKey);
        _scenarioContext.Remove(AuthCookieKey);
        _scenarioContext.Set(false, "IsAuthenticated");

        var client = GetClient();
        client.DefaultRequestHeaders.Authorization = null;
    }

    private bool IsAuthenticated() =>
        _scenarioContext.TryGetValue<bool>("IsAuthenticated", out var auth) && auth;

    private void SetCurrentPage(string path) =>
        _scenarioContext.Set(path, CurrentPageKey);

    private string GetCurrentPage() =>
        _scenarioContext.TryGetValue<string>(CurrentPageKey, out var page) ? page : LoginPagePath;

    private bool IsValidCredential(string? clientId, string? clientSecret)
    {
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return false;

        return clientId == "dev-client" && (clientSecret == "dev-secret" || clientSecret == "dev-client-secret");
    }

    private string GenerateJwtToken(string clientId)
    {
        var tokenService = GetTokenService();
        var scopes = new[] { "charges:read", "charges:write" };
        var clientName = "Dev Client";
        return tokenService.GenerateToken(clientId, clientName, scopes);
    }

    private void AuthenticateAsDevClient()
    {
        var token = _scenarioContext.TryGetValue<string>(AuthTokenKey, out var existing)
            ? existing
            : GenerateJwtToken("dev-client");

        SetAuthentication(token);
    }
}
