namespace Shared.Contracts.Interfaces
{
    public interface IOrderQueue
    {
        ValueTask EnqueueAsync(PaymentConfirmedEvent payload, CancellationToken cancellationToken);
        ValueTask<PaymentConfirmedEvent?> DequeueAsync(CancellationToken cancellationToken);
    }
}
