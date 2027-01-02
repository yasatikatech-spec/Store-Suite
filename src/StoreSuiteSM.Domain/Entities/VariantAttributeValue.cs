namespace StoreSuiteSM.Domain.Entities;

public class VariantAttributeValue : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }

    public int ProductVariantId { get; set; }
    public ProductVariant ProductVariant { get; set; } = null!;

    public int AttributeId { get; set; }
    public CatalogAttribute Attribute { get; set; } = null!;

    public int? AttributeValueId { get; set; }
    public AttributeValue? AttributeValue { get; set; }

    public string Value { get; set; } = string.Empty;
}
