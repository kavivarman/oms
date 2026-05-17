namespace Shared.Contracts;

public record PendingPingRequest(string CorrelationId);
public record PendingOrder(string OrderId, string CustomerId, string[] Items, decimal Total);
public record PaymentConfirmedEvent(string OrderId, string CustomerId, string[] Items, decimal Total, DateTime PaidAt);
public record InventoryAllocationRequest(string OrderId, string[] Items);
public record InventoryReserveRequest(string OrderId, string[] Items);
public record QueueMessage(Guid Id, PaymentConfirmedEvent Payload, DateTime EnqueuedAt);
