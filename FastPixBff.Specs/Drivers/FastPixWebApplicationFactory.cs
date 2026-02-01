using FastPixBff.Data;
using FastPixBff.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FastPixBff.Specs.Drivers;

public class FastPixWebApplicationFactory : WebApplicationFactory<Program>
{
    public bool SimulateDatabaseFailure { get; set; }
    public string? WebhookToken { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove DbContext
            var dbDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<FastPixDbContext>));
            if (dbDescriptor != null) services.Remove(dbDescriptor);

            // Remove Asaas service
            var asaasDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IAsaasService));
            if (asaasDescriptor != null) services.Remove(asaasDescriptor);

            // Add in-memory database
            services.AddDbContext<FastPixDbContext>(o =>
            {
                if (SimulateDatabaseFailure)
                    o.UseSqlServer("Server=invalid;Database=invalid;Connection Timeout=1");
                else
                    o.UseInMemoryDatabase("TestDb");
            });

            // Register mock with optional webhook token
            if (!string.IsNullOrEmpty(WebhookToken))
                services.AddSingleton<IAsaasService>(new TestMockAsaasService(WebhookToken));
            else
                services.AddSingleton<IAsaasService, MockAsaasService>();
        });

        builder.UseEnvironment("Development");
    }
}

public sealed class TestMockAsaasService(string webhookToken) : MockAsaasService
{
    public override string WebhookToken => webhookToken;
}
