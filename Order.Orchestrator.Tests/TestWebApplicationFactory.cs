using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Order.Orchestrator.Api.Services.Interfaces;

namespace Order.Orchestrator.Tests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public HttpClient CreateClientWithMocks(IOmsClient? omsClient = null, IInventoryClient? inventoryClient = null, Action<IServiceCollection>? configure = null)
    {
        var factory = WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing registrations for the typed HTTP clients
                var toRemove = services.Where(d => d.ServiceType == typeof(IOmsClient) || d.ServiceType == typeof(IInventoryClient)).ToList();
                foreach (var d in toRemove) services.Remove(d);

                if (omsClient is not null) services.AddSingleton(omsClient);
                if (inventoryClient is not null) services.AddSingleton(inventoryClient);

                configure?.Invoke(services);
            });
        });

        return factory.CreateClient();
    }
}
