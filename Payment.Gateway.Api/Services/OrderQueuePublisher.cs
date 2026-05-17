using Payment.Gateway.Api.Services.Interfaces;
using Shared.Contracts;

namespace Payment.Gateway.Api.Services
{
    public class OrderQueuePublisher: IOrderQueuePublisher
    {
        private readonly HttpClient _client;

        public OrderQueuePublisher(HttpClient client)
        {
            _client = client;
        }

        public async ValueTask PublishAsync(PaymentConfirmedEvent payload, CancellationToken cancellationToken)
        {
            var response = await _client.PostAsJsonAsync("queue/messages", payload, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }
}
