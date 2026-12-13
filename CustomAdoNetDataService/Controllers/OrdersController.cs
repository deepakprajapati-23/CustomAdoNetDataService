using Microsoft.AspNetCore.Mvc;
using CustomAdoNetDataService.Data;
using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly ProductRepository _repository;
    public OrdersController(ProductRepository repository) => _repository = repository;

    // POST api/orders
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Items.Count == 0 ||
            request.Items.Any(i => i.ProductId <= 0 || i.Quantity <= 0))
            return BadRequest(new { message = "Provide a customer name and valid order items." });

        try
        {
            int orderId = await _repository.CreateOrderAsync(request);
            return Ok(new { orderId, message = "Order created successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
