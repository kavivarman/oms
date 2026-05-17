using Order.Orchestrator.Api.Services.Interfaces;
using Shared.Contracts;

namespace Order.Orchestrator.Api.Services;

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _client;
    private readonly ILogger<InventoryClient> _logger;

    public InventoryClient(HttpClient client, ILogger<InventoryClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task AllocateAsync(InventoryAllocationRequest request, CancellationToken cancellationToken)
    {
        var response = await _client.PostAsJsonAsync("inventory/allocate", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Inventory allocate failed for OrderId={OrderId} Status={Status}", request.OrderId, response.StatusCode);
        }
        response.EnsureSuccessStatusCode();
    }

    public async Task ReserveAsync(InventoryReserveRequest request, CancellationToken cancellationToken)
    {
        var response = await _client.PostAsJsonAsync("inventory/reserve", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Inventory reserve failed for OrderId={OrderId} Status={Status}", request.OrderId, response.StatusCode);
        }
        response.EnsureSuccessStatusCode();
    }
}
