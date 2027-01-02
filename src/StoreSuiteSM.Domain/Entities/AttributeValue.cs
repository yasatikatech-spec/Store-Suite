namespace StoreSuiteSM.Domain.Entities;

public class AttributeValue : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }

    public int AttributeId { get; set; }
    public CatalogAttribute Attribute { get; set; } = null!;

    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
