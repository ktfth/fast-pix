using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Specs.Drivers;
using TechTalk.SpecFlow;

namespace FastPixBff.Specs.Hooks;

[Binding]
public class TestHooks
{
    private readonly ScenarioContext _scenarioContext;

    public TestHooks(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [BeforeScenario]
    public async Task BeforeScenario()
    {
        var factory = new FastPixWebApplicationFactory();
        _scenarioContext.Set(factory);

        var client = factory.CreateClient();

        // Authenticate with dev credentials to get JWT token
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

        _scenarioContext.Set(client);
    }

    [AfterScenario]
    public void AfterScenario()
    {
        if (_scenarioContext.TryGetValue<FastPixWebApplicationFactory>(out var factory))
        {
            factory.Dispose();
        }

        if (_scenarioContext.TryGetValue<HttpClient>(out var client))
        {
            client.Dispose();
        }
    }
}
