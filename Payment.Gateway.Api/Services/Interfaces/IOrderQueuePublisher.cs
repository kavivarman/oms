using Shared.Contracts;

namespace Payment.Gateway.Api.Services.Interfaces
{
    public interface IOrderQueuePublisher
    {
        ValueTask PublishAsync(PaymentConfirmedEvent payload, CancellationToken cancellationToken);
    }
}
