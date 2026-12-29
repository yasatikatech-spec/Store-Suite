using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Services;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Storefront")]
[Route("api/storefront/catalog")]
public sealed class StorefrontCatalogController(IStorefrontCatalogService catalogService) : ControllerBase
{
    /// <summary>Returns category navigation and filtered storefront product cards.</summary>
    [HttpGet]
    [ProducesResponseType<StorefrontCatalogResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StorefrontCatalogResponse>> GetCatalog(
        [FromQuery(Name = "q")] string? searchTerm,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? inStock,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var catalog = await catalogService.GetCatalogAsync(
            searchTerm,
            categoryId,
            minPrice,
            maxPrice,
            inStock,
            sort,
            page,
            cancellationToken);

        return Ok(catalog);
    }
}
