using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Authorize]
[Route("api/admin/categories")]
public sealed class AdminCategoriesController(
    ICategoryService categoryService,
    IProductTypeService productTypeService,
    ICloudinaryImageService imageService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    /// <summary>Returns categories matching the optional search query.</summary>
    [HttpGet]
    [ProducesResponseType<AdminCategoryListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminCategoryListResponse>> GetCategories(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var safePage = Math.Max(page, 1);
        var safePageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await categoryService.GetPagedAsync(search, safePage, safePageSize);
        var allCategories = await categoryService.GetAllAsync(cancellationToken);
        return Ok(new AdminCategoryListResponse(
            result.Items.Select(category => ToResponse(category, allCategories)).ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages));
    }

    /// <summary>Returns a category with its immediate subcategories.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<AdminCategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminCategoryResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var category = await categoryService.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        var allCategories = await categoryService.GetAllAsync(cancellationToken);
        return Ok(ToResponse(category, allCategories));
    }

    /// <summary>Returns product-type and top-level category choices for the category editor.</summary>
    [HttpGet("lookups")]
    [ProducesResponseType<AdminCategoryLookupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminCategoryLookupResponse>> GetLookups()
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var types = await productTypeService.GetAllAsync();
        var parents = await categoryService.GetTopLevelAsync();
        return Ok(new AdminCategoryLookupResponse(
            types.Select(type => new AdminCategoryOptionResponse(type.Id, type.Name, type.Id)).ToList(),
            parents.Select(category => new AdminCategoryOptionResponse(
                category.Id,
                category.Name,
                category.ProductTypeId))
                .ToList()));
    }

    /// <summary>Creates a category and returns its resource location.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<AdminCategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminCategoryResponse>> Create(
        [FromForm] SaveAdminCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var imageUrl = await UploadImageAsync(request.ImageFile, request.ImageUrl);
        if (request.ImageFile is not null && imageUrl is null)
        {
            return ImageUploadUnavailable();
        }

        var result = await categoryService.CreateAsync(new CategoryDto
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            ImageUrl = imageUrl,
            ProductTypeId = request.ProductTypeId,
            IsActive = request.IsActive,
            ParentCategoryId = request.ParentCategoryId
        });

        if (!result.Succeeded || result.Data is null)
        {
            await DeleteUploadedImageAsync(imageUrl, request.ImageFile);
            return BadRequest(ApiProblem(StatusCodes.Status400BadRequest, "Category could not be created", result.Error ?? "The category could not be created."));
        }

        var categories = await categoryService.GetAllAsync(cancellationToken);
        var response = ToResponse(result.Data, categories);
        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, response);
    }

    /// <summary>Updates an existing category and optionally replaces its image.</summary>
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<AdminCategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminCategoryResponse>> Update(
        int id,
        [FromForm] SaveAdminCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var existing = await categoryService.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        var imageUrl = await UploadImageAsync(request.ImageFile, request.ImageUrl);
        if (request.ImageFile is not null && imageUrl is null)
        {
            return ImageUploadUnavailable();
        }

        var result = await categoryService.UpdateAsync(new CategoryDto
        {
            Id = id,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            ImageUrl = imageUrl,
            ProductTypeId = request.ProductTypeId,
            IsActive = request.IsActive,
            ParentCategoryId = request.ParentCategoryId
        });

        if (!result.Succeeded || result.Data is null)
        {
            await DeleteUploadedImageAsync(imageUrl, request.ImageFile);
            return BadRequest(ApiProblem(StatusCodes.Status400BadRequest, "Category could not be updated", result.Error ?? "The category could not be updated."));
        }

        var categories = await categoryService.GetAllAsync(cancellationToken);
        return Ok(ToResponse(result.Data, categories));
    }

    /// <summary>Deletes a category that is not referenced by products or subcategories.</summary>
    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasCategoriesAccessAsync())
        {
            return AccessDenied();
        }

        var result = await categoryService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            var statusCode = string.Equals(result.Error, "Category not found.", StringComparison.OrdinalIgnoreCase)
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return StatusCode(statusCode, ApiProblem(
                statusCode,
                statusCode == StatusCodes.Status404NotFound ? "Category not found" : "Category cannot be deleted",
                result.Error ?? "The category could not be deleted."));
        }

        return NoContent();
    }

    private async Task<bool> HasCategoriesAccessAsync() =>
        await rolePermissionService.HasAccessAsync(User, AppModule.Categories);

    private async Task<string?> UploadImageAsync(Microsoft.AspNetCore.Http.IFormFile? file, string? existingUrl)
    {
        if (file is null)
        {
            return existingUrl;
        }

        if (!imageService.IsConfigured)
        {
            return null;
        }

        return await imageService.UploadAsync(file, "yasatika-styles/categories");
    }

    private async Task DeleteUploadedImageAsync(string? imageUrl, Microsoft.AspNetCore.Http.IFormFile? file)
    {
        if (file is null || string.IsNullOrWhiteSpace(imageUrl))
        {
            return;
        }

        var publicId = imageService.ExtractPublicId(imageUrl);
        if (publicId is not null)
        {
            await imageService.DeleteAsync(publicId);
        }
    }

    private static AdminCategoryResponse ToResponse(
        CategoryDto category,
        IReadOnlyList<CategoryDto> allCategories) =>
        new(
            category.Id,
            category.Name,
            category.Description,
            category.ImageUrl,
            category.ProductTypeId,
            category.ProductTypeName,
            category.IsActive,
            category.ProductItemCount,
            category.ParentCategoryId,
            category.ParentCategoryName,
            category.SubcategoryCount,
            allCategories
                .Where(candidate => candidate.ParentCategoryId == category.Id)
                .OrderBy(candidate => candidate.Name)
                .Select(subcategory => ToResponse(subcategory, []))
                .ToList());

    private ObjectResult ImageUploadUnavailable() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, ApiProblem(
            StatusCodes.Status503ServiceUnavailable,
            "Image upload is unavailable",
            "Image uploads are not configured. Configure Cloudinary or submit a category without an image."));

    private ObjectResult AccessDenied() =>
        StatusCode(StatusCodes.Status403Forbidden, ApiProblem(
            StatusCodes.Status403Forbidden,
            "Access denied",
            "Your role does not have permission to manage categories."));

    private ProblemDetails ApiProblem(int statusCode, string title, string detail) => new()
    {
        Status = statusCode,
        Title = title,
        Detail = detail,
        Instance = Request.Path
    };
}
