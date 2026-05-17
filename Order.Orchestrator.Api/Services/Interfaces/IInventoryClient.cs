using Shared.Contracts;

namespace Order.Orchestrator.Api.Services.Interfaces
{
    public interface IInventoryClient
    {
        Task AllocateAsync(InventoryAllocationRequest request, CancellationToken cancellationToken);
        Task ReserveAsync(InventoryReserveRequest request, CancellationToken cancellationToken);
    }
}
