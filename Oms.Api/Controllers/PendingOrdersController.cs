using Microsoft.AspNetCore.Mvc;
using Shared.Contracts;

namespace Oms.Api.Controllers;

[ApiController]
[Route("orders")]
public class PendingOrdersController : ControllerBase
{
    [HttpGet("pending")]
    public IActionResult GetPendingOrders()
    {
        var orders = new[]
        {
            new PendingOrder("ORD-100001", "CUS_22", ["HP-Laptop", "Dell-Mouse"], 149.95m),
            new PendingOrder("ORD-100002", "CUS_31", ["2TB Seaget Harddrive"], 59.99m)
        };

        return Ok(orders);
    }
}
