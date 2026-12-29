using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Storefront")]
[Route("api/storefront/customer-feedback")]
public sealed class StorefrontFeedbackController(
    ICloudinaryImageService imageService,
    ICustomerFeedbackPhotoService photoService) : ControllerBase
{
    /// <summary>Returns all photos approved for public display on the customer feedback wall.</summary>
    [HttpGet("wall")]
    [ProducesResponseType<IReadOnlyList<StorefrontFeedbackPhotoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StorefrontFeedbackPhotoResponse>>> GetWall(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var photos = await photoService.GetFeaturedAsync(int.MaxValue);
        return Ok(photos.Select(photo => new StorefrontFeedbackPhotoResponse(
            photo.ImageUrl,
            photo.CustomerName,
            photo.Rating,
            new DateTimeOffset(DateTime.SpecifyKind(photo.CreatedAt, DateTimeKind.Utc))))
            .ToList());
    }

    /// <summary>Uploads a customer photo and stores its feedback record.</summary>
    [HttpPost("photos")]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<StorefrontSubmissionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<StorefrontSubmissionResponse>> SubmitPhoto(
        [FromForm] StorefrontFeedbackPhotoRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Photo is null || request.Photo.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Photo is required",
                Detail = "Choose a photo file before submitting.",
                Instance = Request.Path
            });
        }

        if (!imageService.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Photo upload is unavailable",
                Detail = "Photo uploads are not configured right now. Please try again later.",
                Instance = Request.Path
            });
        }

        var imageUrl = await imageService.UploadAsync(request.Photo, "yasatika-styles/customer-feedback");
        var result = await photoService.SubmitAsync(imageUrl, request.CustomerName, request.Rating);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Photo feedback could not be submitted",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return Ok(new StorefrontSubmissionResponse("Thanks for sharing your photo!"));
    }
}
