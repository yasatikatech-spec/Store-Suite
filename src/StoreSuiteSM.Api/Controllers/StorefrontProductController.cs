using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Storefront")]
[Route("api/storefront/products")]
public sealed class StorefrontProductController(
    IStorefrontProductService productService,
    IProductReviewService reviewService,
    IStockNotificationRequestService stockNotificationService) : ControllerBase
{
    /// <summary>Returns a published product, its variants, approved reviews, and recommendations.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<StorefrontProductDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StorefrontProductDetailsResponse>> GetDetails(
        int id,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetDetailsAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    /// <summary>Accepts a customer review for moderation; it is not shown until approved by an administrator.</summary>
    [HttpPost("{id:int}/reviews")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<StorefrontSubmissionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StorefrontSubmissionResponse>> SubmitReview(
        int id,
        StorefrontReviewRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.IsNullOrEmpty(request.Honeypot))
        {
            return Ok(new StorefrontSubmissionResponse("Thanks for sharing your review."));
        }

        var result = await reviewService.SubmitAsync(id, request.CustomerName, request.Rating, request.Comment);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Review could not be submitted",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return Ok(new StorefrontSubmissionResponse("Thanks! Your review will appear after admin approval."));
    }

    /// <summary>Requests a WhatsApp notification when an out-of-stock product becomes available.</summary>
    [HttpPost("{id:int}/stock-notifications")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<StorefrontSubmissionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StorefrontSubmissionResponse>> RequestStockNotification(
        int id,
        StorefrontStockNotificationRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await stockNotificationService.RequestAsync(id, request.Contact);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Stock notification could not be requested",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return Ok(new StorefrontSubmissionResponse("Thanks! We'll message you on WhatsApp as soon as it's back."));
    }
}
