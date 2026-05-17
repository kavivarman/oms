using Microsoft.AspNetCore.Mvc;
using Shared.Contracts;
using Shared.Contracts.Interfaces;

namespace Order.Orchestrator.Api.Controllers;

[ApiController]
[Route("queue")]
public class QueueController : ControllerBase
{
    private readonly IOrderQueue _queue;

    public QueueController(IOrderQueue queue)
    {
        _queue = queue;
    }

    [HttpPost("messages")]
    public async Task<IActionResult> Publish([FromBody] PaymentConfirmedEvent request, CancellationToken cancellationToken)
    {
        await _queue.EnqueueAsync(request, cancellationToken);
        return Accepted(new { request.OrderId, Status = "Enqueued" });
    }
}
