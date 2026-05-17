using Microsoft.AspNetCore.Mvc;
using Shared.Contracts;

namespace Inventory.Service.Api.Controllers;

[ApiController]
[Route("inventory")]
public class InventoryController : ControllerBase
{
    [HttpPost("allocate")]
    public IActionResult Allocate([FromBody] InventoryAllocationRequest request)
    {
        return Accepted(new { request.OrderId, Status = "Allocated", ReceivedAt = DateTime.UtcNow });
    }

    [HttpPost("reserve")]
    public IActionResult Reserve([FromBody] InventoryReserveRequest request)
    {
        return Accepted(new { request.OrderId, Status = "Reserved", ReceivedAt = DateTime.UtcNow });
    }
}
