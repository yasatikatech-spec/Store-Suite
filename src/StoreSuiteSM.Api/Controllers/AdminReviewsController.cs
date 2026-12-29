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
[Route("api/admin/reviews")]
public sealed class AdminReviewsController(
    IProductReviewService reviewService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<AdminReviewPageResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminReviewPageResponse>> GetReviews(
        [FromQuery] string? search,
        [FromQuery] bool? isApproved,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);
        var result = await reviewService.GetPagedAsync(search, isApproved, safePage, safePageSize);
        return Ok(new AdminReviewPageResponse(
            result.Items.Select(review => new AdminReviewResponse(
                review.Id,
                review.ProductItemId,
                review.ProductName,
                review.CustomerName,
                review.Rating,
                review.Comment,
                review.IsApproved,
                review.IsFeatured,
                new DateTimeOffset(DateTime.SpecifyKind(review.CreatedAt, DateTimeKind.Utc))))
                .ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages));
    }

    [HttpPost("{id:int}/approve")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(int id)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await reviewService.ApproveAsync(id);
        if (!result.Succeeded)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Review not found",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return NoContent();
    }

    [HttpPut("{id:int}/featured")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetFeatured(int id, SetAdminFeaturedRequest request)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await reviewService.SetFeaturedAsync(id, request.IsFeatured);
        if (!result.Succeeded)
        {
            var statusCode = result.Error == "Review not found."
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return StatusCode(statusCode, new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode == StatusCodes.Status404NotFound ? "Review not found" : "Review cannot be featured",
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
        var result = await reviewService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Review not found",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Reviews);

    private ObjectResult AccessDenied() => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
    {
        Status = StatusCodes.Status403Forbidden,
        Title = "Access denied",
        Detail = "Your role does not have permission to manage reviews.",
        Instance = Request.Path
    });
}
