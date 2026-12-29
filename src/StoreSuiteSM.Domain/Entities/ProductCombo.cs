namespace StoreSuiteSM.Domain.Entities;

public class ProductCombo : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    // Flat price for the whole bundle, set directly by admin - independent of what the included
    // products cost individually. See OnlineOrder.ComboPrice for how this flows through checkout.
    public decimal ComboPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<ProductComboItem> Items { get; set; } = new List<ProductComboItem>();
}
