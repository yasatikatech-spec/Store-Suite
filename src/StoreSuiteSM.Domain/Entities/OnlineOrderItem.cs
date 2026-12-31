namespace StoreSuiteSM.Domain.Entities;

public class OnlineOrderItem : BaseEntity
{
    public int OnlineOrderId { get; set; }
    public OnlineOrder OnlineOrder { get; set; } = null!;

    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    // Snapshots of the product's name/price at order time, so later admin edits to the catalog
    // don't retroactively change what a past order says the customer was shown and ordered.
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
