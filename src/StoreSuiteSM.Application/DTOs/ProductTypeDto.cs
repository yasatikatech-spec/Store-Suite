using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class ProductTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "Piece";
    public bool TracksStock { get; set; } = true;
    public bool AllowsDecimalQuantity { get; set; }
    public bool IsActive { get; set; }
    public int CategoryCount { get; set; }
    public int ProductItemCount { get; set; }
    public List<ProductTypeAttributeDto> Attributes { get; set; } = new();
}

public class ProductTypeAttributeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProductAttributeDataType DataType { get; set; }
    public bool IsRequired { get; set; }
    public bool IsVariant { get; set; }
    public int DisplayOrder { get; set; }
    public string? DefaultValue { get; set; }
}

public class ProductAttributeValueDto
{
    public int ProductTypeAttributeId { get; set; }
    public string AttributeName { get; set; } = string.Empty;
    public ProductAttributeDataType DataType { get; set; }
    public bool IsRequired { get; set; }
    public string? Value { get; set; }
}
