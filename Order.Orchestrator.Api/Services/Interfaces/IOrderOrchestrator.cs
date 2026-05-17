using Shared.Contracts;

namespace Order.Orchestrator.Api.Services.Interfaces
{

    public interface IOrderOrchestrator
    {
        Task SyncPendingOrdersAsync(string correlationId, CancellationToken cancellationToken);
        Task ProcessPaymentConfirmedAsync(PaymentConfirmedEvent paymentConfirmed, CancellationToken cancellationToken);
    }
}
