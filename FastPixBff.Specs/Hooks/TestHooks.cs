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
    public void BeforeScenario()
    {
        var factory = new FastPixWebApplicationFactory();
        _scenarioContext.Set(factory);
        _scenarioContext.Set(factory.CreateClient());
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
