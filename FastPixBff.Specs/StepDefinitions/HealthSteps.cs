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
    public void GivenQueOBancoDeDadosEstaAcessivel()
    {
        RecreateFactoryWithSettings(simulateDatabaseFailure: false);
    }

    [Given(@"que o banco de dados nao esta acessivel")]
    public void GivenQueOBancoDeDadosNaoEstaAcessivel()
    {
        RecreateFactoryWithSettings(simulateDatabaseFailure: true);
    }

    private void RecreateFactoryWithSettings(bool simulateDatabaseFailure)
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

        _scenarioContext.Set(factory);
        _scenarioContext.Set(factory.CreateClient());
    }
}
