using Order.Orchestrator.Api.Services.Interfaces;
using Shared.Contracts;

namespace Order.Orchestrator.Api.Services;

public class OmsClient : IOmsClient
{
    private readonly HttpClient _client;
    private readonly ILogger<OmsClient> _logger;

    public OmsClient(HttpClient client, ILogger<OmsClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<PendingOrder[]> GetPendingOrdersAsync(CancellationToken cancellationToken)
    {
        try
        {
            var response = await _client.GetFromJsonAsync<PendingOrder[]>("orders/pending", cancellationToken);
            return response ?? Array.Empty<PendingOrder>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch pending orders from OMS");
            return Array.Empty<PendingOrder>();
        }
    }
}
