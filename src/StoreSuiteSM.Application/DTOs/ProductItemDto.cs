namespace StoreSuiteSM.Application.DTOs;

public class ProductItemDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    public int ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public List<ProductAttributeValueDto> AttributeValues { get; set; } = new();

    public int ReorderLevel { get; set; }
    public decimal GstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Sum of QuantityRemaining across all batches — not a stored column.</summary>
    public decimal QuantityInStock { get; set; }
    public bool IsBelowReorderLevel { get; set; }

    /// <summary>Admin override: storefront-side out-of-stock regardless of real batch stock.</summary>
    public bool IsMarkedOutOfStock { get; set; }

    /// <summary>What the storefront should actually treat as "can't be ordered" — either real
    /// stock is zero, or the admin manually flagged it. Never used for admin-side Sales/Purchase
    /// Orders/Sale Estimations, which only care about real stock.</summary>
    public bool IsOutOfStock => QuantityInStock <= 0 || IsMarkedOutOfStock;

    /// <summary>Storefront photos, in display order. First one is the primary/thumbnail image.</summary>
    public List<ProductImageDto> Images { get; set; } = new();
    public decimal? StorefrontPrice { get; set; }

    /// <summary>"Original" price shown struck-through on Special Offers when higher than
    /// StorefrontPrice — no separate on-offer flag, the comparison itself is the signal.</summary>
    public decimal? CompareAtPrice { get; set; }
    public bool IsPublishedOnline { get; set; }
    /// <summary>Shown in the Home page's "Our Bestsellers" row when true.</summary>
    public bool IsFeatured { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ProductImageDto
{
    public string Url { get; set; } = string.Empty;
    public string? Description { get; set; }
}
