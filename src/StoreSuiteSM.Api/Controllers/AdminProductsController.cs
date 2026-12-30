using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/products")]
public sealed class AdminProductsController(
    IProductItemService productItemService,
    IProductBatchService batchService,
    ICategoryService categoryService,
    IProductTypeService productTypeService,
    ICloudinaryImageService imageService,
    IProductImageCleanupService imageCleanupService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductItemDto>>> GetPaged(
        string? search = null,
        int? categoryId = null,
        bool? isPublishedOnline = null,
        string? stockFilter = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await productItemService.GetPagedAsync(
            search, categoryId, isPublishedOnline, stockFilter, sortBy, sortDir, page, Math.Clamp(pageSize, 1, 200)));
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var categories = await categoryService.GetAllAsync();
        var productTypes = await productTypeService.GetAllAsync();
        return Ok(new
        {
            categories = categories.Select(c => new { c.Id, c.Name, c.ProductTypeId, c.IsActive }),
            productTypes = productTypes.Where(t => t.IsActive).Select(t => new { t.Id, t.Name, t.Attributes })
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var item = await productItemService.GetByIdAsync(id);
        if (item is null) return NotFound();
        var batches = await batchService.GetByProductIdAsync(id);
        return Ok(new { product = item, batches });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductItemDto>> Create([FromForm] ProductUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();

        var images = ParseImages(form.ExistingImagesJson);
        if (form.ImageFiles is { Count: > 0 })
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Cloudinary is not configured.");
            }
            foreach (var file in form.ImageFiles)
            {
                var url = await imageService.UploadAsync(file, "storesuite/products");
                images.Add(new ProductImageDto { Url = url });
            }
        }

        var dto = new ProductItemDto
        {
            Sku = form.Sku.Trim(),
            Barcode = string.IsNullOrWhiteSpace(form.Barcode) ? null : form.Barcode.Trim(),
            Name = form.Name.Trim(),
            Description = form.Description,
            CategoryId = form.CategoryId,
            ProductTypeId = form.ProductTypeId,
            ReorderLevel = form.ReorderLevel,
            GstRate = form.GstRate,
            HsnCode = string.IsNullOrWhiteSpace(form.HsnCode) ? null : form.HsnCode.Trim(),
            IsActive = form.IsActive,
            IsMarkedOutOfStock = form.IsMarkedOutOfStock,
            StorefrontPrice = form.StorefrontPrice,
            CompareAtPrice = form.CompareAtPrice,
            IsPublishedOnline = form.IsPublishedOnline,
            IsFeatured = form.IsFeatured,
            Images = images,
            AttributeValues = ParseAttributes(form.AttributesJson)
        };

        var result = await productItemService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductItemDto>> Update(int id, [FromForm] ProductUpsertForm form)
    {
        if (!await HasAccessAsync()) return Forbid();
        var existing = await productItemService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var images = ParseImages(form.ExistingImagesJson);
        if (form.ImageFiles is { Count: > 0 })
        {
            if (!imageService.IsConfigured)
            {
                return Problem(statusCode: 400, title: "Image upload not configured", detail: "Cloudinary is not configured.");
            }
            foreach (var file in form.ImageFiles)
            {
                var url = await imageService.UploadAsync(file, "storesuite/products");
                images.Add(new ProductImageDto { Url = url });
            }
        }

        var removedUrls = existing.Images
            .Select(i => i.Url)
            .Where(u => images.All(kept => kept.Url != u))
            .ToList();

        var dto = new ProductItemDto
        {
            Id = id,
            Sku = form.Sku.Trim(),
            Barcode = string.IsNullOrWhiteSpace(form.Barcode) ? null : form.Barcode.Trim(),
            Name = form.Name.Trim(),
            Description = form.Description,
            CategoryId = form.CategoryId,
            ProductTypeId = form.ProductTypeId,
            ReorderLevel = form.ReorderLevel,
            GstRate = form.GstRate,
            HsnCode = string.IsNullOrWhiteSpace(form.HsnCode) ? null : form.HsnCode.Trim(),
            IsActive = form.IsActive,
            IsMarkedOutOfStock = form.IsMarkedOutOfStock,
            StorefrontPrice = form.StorefrontPrice,
            CompareAtPrice = form.CompareAtPrice,
            IsPublishedOnline = form.IsPublishedOnline,
            IsFeatured = form.IsFeatured,
            Images = images,
            AttributeValues = ParseAttributes(form.AttributesJson)
        };

        var result = await productItemService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);

        foreach (var removed in removedUrls)
        {
            await imageCleanupService.DeleteIfUnusedAsync(removed);
        }

        return Ok(result.Data);
    }

    [HttpPost("{id:int}/toggle-out-of-stock")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductItemDto>> ToggleOutOfStock(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var item = await productItemService.GetByIdAsync(id);
        if (item is null) return NotFound();

        item.IsMarkedOutOfStock = !item.IsMarkedOutOfStock;
        var result = await productItemService.UpdateAsync(item);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Toggle failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var existing = await productItemService.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await productItemService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);

        foreach (var img in existing.Images)
        {
            await imageCleanupService.DeleteIfUnusedAsync(img.Url);
        }

        return NoContent();
    }

    private static List<ProductImageDto> ParseImages(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<ProductImageDto>();
        return JsonSerializer.Deserialize<List<ProductImageDto>>(json, JsonOptions) ?? new List<ProductImageDto>();
    }

    private static List<ProductAttributeValueDto> ParseAttributes(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<ProductAttributeValueDto>();
        return JsonSerializer.Deserialize<List<ProductAttributeValueDto>>(json, JsonOptions) ?? new List<ProductAttributeValueDto>();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Products);

    public sealed class ProductUpsertForm
    {
        public string Sku { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public int ProductTypeId { get; set; }
        public int ReorderLevel { get; set; }
        public decimal GstRate { get; set; }
        public string? HsnCode { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsMarkedOutOfStock { get; set; }
        public decimal? StorefrontPrice { get; set; }
        public decimal? CompareAtPrice { get; set; }
        public bool IsPublishedOnline { get; set; }
        public bool IsFeatured { get; set; }
        public string? ExistingImagesJson { get; set; }
        public string? AttributesJson { get; set; }
        public List<IFormFile>? ImageFiles { get; set; }
    }
}
