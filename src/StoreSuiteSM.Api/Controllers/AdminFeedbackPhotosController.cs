using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Authorize]
[Route("api/admin/feedback-photos")]
public sealed class AdminFeedbackPhotosController(
    ICustomerFeedbackPhotoService photoService,
    ICloudinaryImageService imageService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminFeedbackPhotoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminFeedbackPhotoResponse>>> GetPhotos()
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var photos = await photoService.GetAllAsync();
        return Ok(photos.Select(photo => new AdminFeedbackPhotoResponse(
            photo.Id,
            photo.ImageUrl,
            photo.CustomerName,
            photo.Rating,
            photo.IsFeatured,
            new DateTimeOffset(DateTime.SpecifyKind(photo.CreatedAt, DateTimeKind.Utc))))
            .ToList());
    }

    [HttpPut("{id:int}/featured")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetFeatured(int id, SetAdminFeaturedRequest request)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await photoService.SetFeaturedAsync(id, request.IsFeatured);
        if (!result.Succeeded)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Feedback photo not found",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var photo = await photoService.GetByIdAsync(id);
        if (photo is null) return NotFound();

        var result = await photoService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Feedback photo not found",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        var publicId = imageService.ExtractPublicId(photo.ImageUrl);
        if (publicId is not null)
        {
            await imageService.DeleteAsync(publicId);
        }

        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.FeedbackPhotos);

    private ObjectResult AccessDenied() => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
    {
        Status = StatusCodes.Status403Forbidden,
        Title = "Access denied",
        Detail = "Your role does not have permission to manage customer feedback photos.",
        Instance = Request.Path
    });
}
