namespace StoreSuiteSM.Domain.Entities;

public class ProductComboItem : BaseEntity
{
    public int ComboId { get; set; }
    public ProductCombo Combo { get; set; } = null!;

    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public decimal Quantity { get; set; } = 1;

    public ICollection<ProductComboItemAlternative> Alternatives { get; set; } = new List<ProductComboItemAlternative>();
}
