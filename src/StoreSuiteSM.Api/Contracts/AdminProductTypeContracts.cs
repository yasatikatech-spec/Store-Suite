using System.ComponentModel.DataAnnotations;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Api.Contracts;

/// <summary>Product-type attribute used by the admin editor.</summary>
public sealed record AdminProductTypeAttributeResponse(
    int Id,
    string Name,
    ProductAttributeDataType DataType,
    bool IsRequired,
    bool IsVariant,
    int DisplayOrder,
    string? DefaultValue);

/// <summary>Product type and its dynamic attributes.</summary>
public sealed record AdminProductTypeResponse(
    int Id,
    string Name,
    string Unit,
    bool TracksStock,
    bool AllowsDecimalQuantity,
    bool IsActive,
    int CategoryCount,
    int ProductItemCount,
    IReadOnlyList<AdminProductTypeAttributeResponse> Attributes);

/// <summary>Payload for creating or updating a product type.</summary>
public sealed record SaveAdminProductTypeRequest
{
    /// <summary>The product type name.</summary>
    [Required, StringLength(100)]
    public required string Name { get; init; }

    [StringLength(30)]
    public string Unit { get; init; } = "Piece";

    public bool TracksStock { get; init; } = true;

    public bool AllowsDecimalQuantity { get; init; }

    /// <summary>Whether this type is available for new categories and products.</summary>
    public bool IsActive { get; init; } = true;

    /// <summary>Dynamic product attributes associated with this type.</summary>
    public List<SaveAdminProductTypeAttributeRequest> Attributes { get; init; } = [];
}

/// <summary>Attribute definition included in a product-type save request.</summary>
public sealed record SaveAdminProductTypeAttributeRequest
{
    /// <summary>Existing attribute identifier, or zero for a new attribute.</summary>
    public int Id { get; init; }

    /// <summary>The attribute name.</summary>
    [Required, StringLength(100)]
    public required string Name { get; init; }

    /// <summary>The value data type.</summary>
    public ProductAttributeDataType DataType { get; init; }

    /// <summary>Whether a product must provide a value for this attribute.</summary>
    public bool IsRequired { get; init; }

    /// <summary>Whether this attribute creates product variants (e.g. Size, Colour).</summary>
    public bool IsVariant { get; init; }

    /// <summary>Optional default value.</summary>
    [StringLength(200)]
    public string? DefaultValue { get; init; }
}
