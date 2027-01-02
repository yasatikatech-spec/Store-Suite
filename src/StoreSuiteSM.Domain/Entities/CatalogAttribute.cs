using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class CatalogAttribute : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProductAttributeDataType DataType { get; set; } = ProductAttributeDataType.Text;
    public bool IsActive { get; set; } = true;

    public ICollection<AttributeValue> Values { get; set; } = new List<AttributeValue>();
    public ICollection<ProductTypeAttribute> ProductTypeLinks { get; set; } = new List<ProductTypeAttribute>();
}
