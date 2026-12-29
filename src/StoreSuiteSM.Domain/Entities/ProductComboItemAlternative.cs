namespace StoreSuiteSM.Domain.Entities;

public class ProductComboItemAlternative : BaseEntity
{
    public int ComboItemId { get; set; }
    public ProductComboItem ComboItem { get; set; } = null!;

    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    // Added to (or, if negative, subtracted from) the combo's flat ComboPrice when the customer
    // picks this alternative instead of the slot's own default product. Always reuses the slot's
    // own Quantity - there is no independent quantity per alternative.
    public decimal PriceAdjustment { get; set; }
}
