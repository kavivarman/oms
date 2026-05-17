using Shared.Contracts;

namespace Order.Orchestrator.Api.Services.Interfaces
{

    public interface IOmsClient
    {
        Task<PendingOrder[]> GetPendingOrdersAsync(CancellationToken cancellationToken);
    }
}
