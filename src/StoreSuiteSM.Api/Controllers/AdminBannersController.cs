using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/banners")]
public sealed class AdminBannersController(
    IBannerService bannerService,
    ICloudinaryImageService imageService,
    IProductImageCleanupService imageCleanupService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BannerDto>>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await bannerService.GetAllOrderedAsync());
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<BannerDto>> Create([FromForm] BannerUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();

        var imageUrl = form.ImageUrl;
        if (form.ImageFile is not null)
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Image upload isn't configured yet. Set up Cloudinary first.");
            }
            imageUrl = await imageService.UploadAsync(form.ImageFile, "yasatika-styles/banners");
        }

        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return Problem(statusCode: 400, title: "Image required", detail: "Please choose a banner image.");
        }

        var result = await bannerService.CreateAsync(new BannerDto
        {
            ImageUrl = imageUrl,
            LinkUrl = form.LinkUrl,
            DisplayOrder = form.DisplayOrder,
            IsActive = form.IsActive
        });

        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);

        var created = (await bannerService.GetAllOrderedAsync()).OrderByDescending(b => b.Id).FirstOrDefault();
        return Ok(created);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<BannerDto>> Update(int id, [FromForm] BannerUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();

        var existing = await bannerService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var imageUrl = form.ImageUrl ?? existing.ImageUrl;
        if (form.ImageFile is not null)
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Image upload isn't configured yet. Set up Cloudinary first.");
            }
            imageUrl = await imageService.UploadAsync(form.ImageFile, "yasatika-styles/banners");
            await imageCleanupService.DeleteIfUnusedAsync(existing.ImageUrl);
        }

        var result = await bannerService.UpdateAsync(new BannerDto
        {
            Id = id,
            ImageUrl = imageUrl,
            LinkUrl = form.LinkUrl,
            DisplayOrder = form.DisplayOrder,
            IsActive = form.IsActive
        });

        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(await bannerService.GetByIdAsync(id));
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var existing = await bannerService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await bannerService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);

        await imageCleanupService.DeleteIfUnusedAsync(existing.ImageUrl);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Banners);

    public sealed class BannerUpsertForm
    {
        public string? ImageUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? LinkUrl { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
