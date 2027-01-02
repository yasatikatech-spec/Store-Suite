namespace StoreSuiteSM.Application.DTOs;

public sealed class ProductGroupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public bool TracksSerial { get; set; }
    public decimal GstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPublishedOnline { get; set; }
    public bool IsFeatured { get; set; }
    public List<ProductVariantDto> Variants { get; set; } = new();
}

public sealed class ProductVariantDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string VariantName { get; set; } = "Default";
    public int ReorderLevel { get; set; } = 5;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? StorefrontPrice { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public decimal QuantityInStock { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsMarkedOutOfStock { get; set; }
    public List<VariantAttributeSelectionDto> AttributeValues { get; set; } = new();
}

public sealed class VariantAttributeSelectionDto
{
    public int AttributeId { get; set; }
    public string AttributeName { get; set; } = string.Empty;
    public int? AttributeValueId { get; set; }
    public string Value { get; set; } = string.Empty;
}

public sealed class UpsertProductGroupRequest
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public int ProductTypeId { get; set; }
    public decimal GstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPublishedOnline { get; set; }
    public bool IsFeatured { get; set; }
    public List<UpsertProductVariantRequest> Variants { get; set; } = new();
}

public sealed class UpsertProductVariantRequest
{
    public int Id { get; set; }
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string VariantName { get; set; } = "Default";
    public int ReorderLevel { get; set; } = 5;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? StorefrontPrice { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsMarkedOutOfStock { get; set; }
    public List<VariantAttributeSelectionDto> AttributeValues { get; set; } = new();
}
