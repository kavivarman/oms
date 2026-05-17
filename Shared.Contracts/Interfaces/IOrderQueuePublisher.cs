namespace Shared.Contracts.Interfaces
{
    internal interface IOrderQueuePublisher
    {
        ValueTask PublishAsync(PaymentConfirmedEvent payload, CancellationToken cancellationToken);
    }
}
