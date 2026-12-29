using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/media-cleanup")]
public sealed class AdminMediaCleanupController(
    IProductImageCleanupService cleanupService,
    ICloudinaryImageService imageService,
    IBannerService bannerService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetReport()
    {
        if (!await HasAccessAsync()) return Forbid();

        if (!imageService.IsConfigured)
        {
            return Ok(new
            {
                isConfigured = false,
                report = new MediaCleanupReport(
                    Array.Empty<OrphanedImageInfo>(),
                    Array.Empty<InactiveProductImageInfo>(),
                    Array.Empty<InactiveCategoryImageInfo>(),
                    Array.Empty<InactiveBannerImageInfo>(),
                    Array.Empty<InactiveComboImageInfo>())
            });
        }

        var report = await cleanupService.BuildReportAsync();
        return Ok(new { isConfigured = true, report });
    }

    [HttpPost("delete")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<object>> DeleteSelected(DeleteMediaRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();

        var deletedCount = 0;

        foreach (var publicId in request.OrphanPublicIds ?? [])
        {
            await imageService.DeleteAsync(publicId);
            deletedCount++;
        }

        foreach (var id in request.ProductImageIds ?? [])
        {
            if (await cleanupService.RemoveProductImageAsync(id)) deletedCount++;
        }

        foreach (var id in request.CategoryIds ?? [])
        {
            if (await cleanupService.ClearCategoryImageAsync(id)) deletedCount++;
        }

        foreach (var id in request.BannerIds ?? [])
        {
            var result = await bannerService.DeleteAsync(id);
            if (result.Succeeded) deletedCount++;
        }

        foreach (var id in request.ComboIds ?? [])
        {
            if (await cleanupService.ClearComboImageAsync(id)) deletedCount++;
        }

        return Ok(new { deletedCount });
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Roles);

    public sealed record DeleteMediaRequest(
        List<string>? OrphanPublicIds,
        List<int>? ProductImageIds,
        List<int>? CategoryIds,
        List<int>? BannerIds,
        List<int>? ComboIds);
}
