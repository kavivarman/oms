using System.Threading.Channels;
using Shared.Contracts;
using Shared.Contracts.Interfaces;

namespace Order.Orchestrator.Api.Services;

public class ChannelOrderQueue : IOrderQueue
{
    private readonly Channel<QueueMessage> _channel = Channel.CreateUnbounded<QueueMessage>();

    public async ValueTask EnqueueAsync(PaymentConfirmedEvent payload, CancellationToken cancellationToken)
    {
        var message = new QueueMessage(Guid.NewGuid(), payload, DateTime.UtcNow);
        await _channel.Writer.WriteAsync(message, cancellationToken);
    }

    public async ValueTask<PaymentConfirmedEvent?> DequeueAsync(CancellationToken cancellationToken)
    {
        // Use WaitToReadAsync and TryRead to avoid blocking if the channel completes
        while (await _channel.Reader.WaitToReadAsync(cancellationToken))
        {
            if (_channel.Reader.TryRead(out var message))
            {
                return message.Payload;
            }
        }

        return null;
    }
}
