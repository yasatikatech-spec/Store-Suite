using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace StoreSuiteSM.Api.Contracts;

/// <summary>Category displayed in the admin workspace.</summary>
public sealed record AdminCategoryResponse(
    int Id,
    string Name,
    string? Description,
    string? ImageUrl,
    int ProductTypeId,
    string ProductTypeName,
    bool IsActive,
    int ProductItemCount,
    int? ParentCategoryId,
    string? ParentCategoryName,
    int SubcategoryCount,
    IReadOnlyList<AdminCategoryResponse> Subcategories);

/// <summary>A paged set of categories returned to the admin workspace.</summary>
public sealed record AdminCategoryListResponse(
    IReadOnlyList<AdminCategoryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>Product type and parent-category choices for the category editor.</summary>
public sealed record AdminCategoryLookupResponse(
    IReadOnlyList<AdminCategoryOptionResponse> ProductTypes,
    IReadOnlyList<AdminCategoryOptionResponse> ParentCategories);

/// <summary>A selectable category or product type.</summary>
public sealed record AdminCategoryOptionResponse(int Id, string Name, int? ProductTypeId = null);

/// <summary>Form data used to create or update an admin category.</summary>
public sealed record SaveAdminCategoryRequest
{
    /// <summary>The category name.</summary>
    [Required, StringLength(150)]
    public required string Name { get; init; }

    /// <summary>Optional category description.</summary>
    [StringLength(500)]
    public string? Description { get; init; }

    /// <summary>The product type associated with this category.</summary>
    [Range(1, int.MaxValue)]
    public int ProductTypeId { get; init; }

    /// <summary>Whether this category is available in the storefront.</summary>
    public bool IsActive { get; init; } = true;

    /// <summary>Optional top-level parent category for a subcategory.</summary>
    [Range(1, int.MaxValue)]
    public int? ParentCategoryId { get; init; }

    /// <summary>The existing image URL to preserve when no replacement file is uploaded.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>Optional replacement tile image.</summary>
    public IFormFile? ImageFile { get; init; }
}
