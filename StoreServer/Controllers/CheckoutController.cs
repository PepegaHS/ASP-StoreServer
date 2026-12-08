using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreServer.models.DTO;
using StoreServer.Services;

namespace StoreServer.Controllers;

[ApiVersionNeutral]
[ApiController]
[Route("api/checkout")]
[Authorize(Roles = "User,Admin")]
public sealed class CheckoutController(IOrderService orders) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Place(CheckoutRequest request, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var order = await orders.CheckoutAsync(userId, request, ct);
            if (order is null)
            {
                return Conflict(new
                {
                    error = "Цена или наличие товара изменились. Обновите корзину и проверьте заказ."
                });
            }

            return StatusCode(StatusCodes.Status201Created, order);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                error = exception.Message
            });
        }
    }
}
