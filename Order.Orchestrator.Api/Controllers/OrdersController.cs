using Microsoft.AspNetCore.Mvc;
using Shared.Contracts;
using Order.Orchestrator.Api.Services.Interfaces;

namespace Order.Orchestrator.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderOrchestrator _orchestrator;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderOrchestrator orchestrator, ILogger<OrdersController> logger)
    {
        _orchestrator = orchestrator;
        _logger = logger;
    }

    [HttpPost("pending-ping")]
    public IActionResult PingPendingOrders([FromBody] PendingPingRequest request)
    {
        _logger.LogInformation("Received pending-ping for CorrelationId={CorrelationId}", request.CorrelationId);
        _ = Task.Run(async () =>
        {
            try
            {
                await _orchestrator.SyncPendingOrdersAsync(request.CorrelationId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background processing failed for CorrelationId={CorrelationId}", request.CorrelationId);
            }
        });

        return Accepted(new { request.CorrelationId, Status = "Queued" });
    }
}
