using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Services;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Storefront")]
[Route("api/storefront")]
public sealed class StorefrontContentController(IStorefrontContentService contentService) : ControllerBase
{
    /// <summary>Returns public store contact and policy information.</summary>
    [HttpGet("contact")]
    [ProducesResponseType<StorefrontPublicSettingsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StorefrontPublicSettingsResponse>> GetContact(
        CancellationToken cancellationToken) =>
        Ok(await contentService.GetPublicSettingsAsync(cancellationToken));

    /// <summary>Returns curated storefront home-page content from active store data.</summary>
    [HttpGet("home")]
    [ProducesResponseType<StorefrontHomeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StorefrontHomeResponse>> GetHome(CancellationToken cancellationToken) =>
        Ok(await contentService.GetHomeAsync(cancellationToken));

    /// <summary>Returns currently active product combos.</summary>
    [HttpGet("combos")]
    [ProducesResponseType<IReadOnlyList<StorefrontComboResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StorefrontComboResponse>>> GetCombos() =>
        Ok(await contentService.GetCombosAsync());

    /// <summary>Returns one active combo.</summary>
    [HttpGet("combos/{id:int}")]
    [ProducesResponseType<StorefrontComboResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StorefrontComboResponse>> GetCombo(int id) =>
        await contentService.GetComboAsync(id) is { } combo ? Ok(combo) : NotFound();

    /// <summary>Returns product groups with a current storefront discount.</summary>
    [HttpGet("offers")]
    [ProducesResponseType<IReadOnlyList<StorefrontProductResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StorefrontProductResponse>>> GetOffers(
        CancellationToken cancellationToken) =>
        Ok(await contentService.GetOffersAsync(cancellationToken));
}
