using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Specs.Drivers;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.StepDefinitions;

[Binding]
public class HealthSteps
{
    private readonly ScenarioContext _scenarioContext;

    public HealthSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [Given(@"que o banco de dados esta acessivel")]
    public async Task GivenQueOBancoDeDadosEstaAcessivel()
    {
        await RecreateFactoryWithSettings(simulateDatabaseFailure: false);
    }

    [Given(@"que o banco de dados nao esta acessivel")]
    public async Task GivenQueOBancoDeDadosNaoEstaAcessivel()
    {
        await RecreateFactoryWithSettings(simulateDatabaseFailure: true);
    }

    private async Task RecreateFactoryWithSettings(bool simulateDatabaseFailure)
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

        // Create new factory with specific settings
        var factory = new FastPixWebApplicationFactory
        {
            SimulateDatabaseFailure = simulateDatabaseFailure
        };

        var client = factory.CreateClient();

        if (!simulateDatabaseFailure)
        {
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
                        new AuthenticationHeaderValue("Bearer", tokenProp.GetString());
                }
            }
        }

        _scenarioContext.Set(factory);
        _scenarioContext.Set(client);
    }
}
