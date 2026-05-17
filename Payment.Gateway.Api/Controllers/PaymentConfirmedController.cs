using Microsoft.AspNetCore.Mvc;
using Payment.Gateway.Api.Services.Interfaces;
using Shared.Contracts;

namespace Payment.Gateway.Api.Controllers;

[ApiController]
public class PaymentConfirmedController : ControllerBase
{
    private readonly IOrderQueuePublisher _publisher;
    private readonly ILogger<PaymentConfirmedController> _logger;

    public PaymentConfirmedController(IOrderQueuePublisher publisher, ILogger<PaymentConfirmedController> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    [HttpPost("payment-confirmed")]
    public async Task<IActionResult> PostPaymentConfirmed([FromBody] PaymentConfirmedEvent paymentConfirmed, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received PaymentConfirmed event for OrderId={OrderId}", paymentConfirmed.OrderId);
        await _publisher.PublishAsync(paymentConfirmed, cancellationToken);
        return Accepted(new { paymentConfirmed.OrderId, Status = "Published" });
    }
}
