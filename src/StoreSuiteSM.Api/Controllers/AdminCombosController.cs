using System.Text.Json;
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
[Route("api/admin/combos")]
public sealed class AdminCombosController(
    IProductComboService comboService,
    IProductItemService productItemService,
    ICloudinaryImageService imageService,
    IProductImageCleanupService imageCleanupService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        var combos = await comboService.GetAllOrderedAsync();
        var products = await productItemService.GetAllAsync();
        return Ok(new
        {
            combos,
            products = products.Where(p => p.IsActive).Select(p => new
            {
                p.Id,
                p.Name,
                p.Sku,
                p.StorefrontPrice,
                imageUrl = p.Images.FirstOrDefault()?.Url
            })
        });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductComboDto>> Create([FromForm] ComboUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();

        var imageUrl = form.ImageUrl;
        if (form.ImageFile is not null)
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Cloudinary is not configured.");
            }
            imageUrl = await imageService.UploadAsync(form.ImageFile, "yasatika-styles/combos");
        }

        var dto = new ProductComboDto
        {
            Name = form.Name.Trim(),
            Description = form.Description,
            ImageUrl = imageUrl,
            ComboPrice = form.ComboPrice,
            IsActive = form.IsActive,
            DisplayOrder = form.DisplayOrder,
            Items = ParseItems(form.ItemsJson)
        };

        var result = await comboService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductComboDto>> Update(int id, [FromForm] ComboUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();
        var existing = await comboService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var imageUrl = form.ImageUrl ?? existing.ImageUrl;
        if (form.ImageFile is not null)
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Cloudinary is not configured.");
            }
            imageUrl = await imageService.UploadAsync(form.ImageFile, "yasatika-styles/combos");
            await imageCleanupService.DeleteIfUnusedAsync(existing.ImageUrl);
        }

        var dto = new ProductComboDto
        {
            Id = id,
            Name = form.Name.Trim(),
            Description = form.Description,
            ImageUrl = imageUrl,
            ComboPrice = form.ComboPrice,
            IsActive = form.IsActive,
            DisplayOrder = form.DisplayOrder,
            Items = ParseItems(form.ItemsJson)
        };

        var result = await comboService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var existing = await comboService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await comboService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);

        await imageCleanupService.DeleteIfUnusedAsync(existing.ImageUrl);
        return NoContent();
    }

    private static List<ProductComboItemDto> ParseItems(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<ProductComboItemDto>();
        return JsonSerializer.Deserialize<List<ProductComboItemDto>>(json, JsonOptions) ?? new List<ProductComboItemDto>();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Combos);

    public sealed class ComboUpsertForm
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
        public decimal ComboPrice { get; set; }
        public bool IsActive { get; set; } = true;
        public int DisplayOrder { get; set; }
        public string? ItemsJson { get; set; }
    }
}
