using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Storefront")]
[Route("api/storefront/checkout")]
public sealed class StorefrontCheckoutController(IStorefrontCheckoutService checkoutService) : ControllerBase
{
    /// <summary>Places a storefront order using server-validated products, prices, stock, and coupon data.</summary>
    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<StorefrontCheckoutResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<StorefrontCheckoutResponse>> PlaceOrder(
        StorefrontCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var result = await checkoutService.PlaceOrderAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Checkout failed",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return Ok(result.Data);
    }
}
