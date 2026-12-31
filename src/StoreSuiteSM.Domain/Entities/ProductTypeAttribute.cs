using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class ProductTypeAttribute : BaseEntity
{
    public int ProductTypeId { get; set; }
    public ProductType ProductType { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public ProductAttributeDataType DataType { get; set; }
    public bool IsRequired { get; set; }
    public bool IsVariant { get; set; }
    public int DisplayOrder { get; set; }

    /// <summary>Pre-fills this attribute's value whenever a new product of this type is created
    /// (still editable per-product). Null/empty means no pre-fill.</summary>
    public string? DefaultValue { get; set; }
}
