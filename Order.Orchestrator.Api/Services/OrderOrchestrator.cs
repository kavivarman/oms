using Order.Orchestrator.Api.Services.Interfaces;
using Shared.Contracts;

namespace Order.Orchestrator.Api.Services;

public class OrderOrchestrator : IOrderOrchestrator
{
    private readonly IOmsClient _omsClient;
    private readonly IInventoryClient _inventoryClient;
    private readonly ILogger<OrderOrchestrator> _logger;

    public OrderOrchestrator(IOmsClient omsClient, IInventoryClient inventoryClient, ILogger<OrderOrchestrator> logger)
    {
        _omsClient = omsClient;
        _inventoryClient = inventoryClient;
        _logger = logger;
    }

    public async Task SyncPendingOrdersAsync(string correlationId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting pending order sync for CorrelationId={CorrelationId}", correlationId);

        try
        {
            var pendingOrders = await _omsClient.GetPendingOrdersAsync(cancellationToken);
            foreach (var order in pendingOrders)
            {
                _logger.LogInformation("Allocating inventory for OrderId={OrderId}", order.OrderId);
                await _inventoryClient.AllocateAsync(new InventoryAllocationRequest(order.OrderId, order.Items), cancellationToken);
            }

            _logger.LogInformation("Completed pending order sync for CorrelationId={CorrelationId}. Count={OrderCount}", correlationId, pendingOrders.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed pending order sync for CorrelationId={CorrelationId}", correlationId);
            throw;
        }
    }

    public async Task ProcessPaymentConfirmedAsync(PaymentConfirmedEvent paymentConfirmed, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing PaymentConfirmed event for OrderId={OrderId}", paymentConfirmed.OrderId);
        await _inventoryClient.ReserveAsync(new InventoryReserveRequest(paymentConfirmed.OrderId, paymentConfirmed.Items), cancellationToken);
    }
}
