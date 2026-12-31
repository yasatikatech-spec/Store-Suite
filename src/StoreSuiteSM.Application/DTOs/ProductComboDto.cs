namespace StoreSuiteSM.Application.DTOs;

public class ProductComboDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public decimal ComboPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public List<ProductComboItemDto> Items { get; set; } = new();

    /// <summary>Sum of each included product's own standalone price (times its quantity in the
    /// combo) — what the customer would pay buying everything separately at full price.</summary>
    public decimal StandaloneTotal => Items.Sum(i => i.StandaloneUnitPrice * i.Quantity);
    public decimal Savings => StandaloneTotal - ComboPrice;
}

public class ProductComboItemDto
{
    // The slot's own persisted Id - identifies which slot a storefront swap selection applies to.
    // Not stable across an admin edit (Items are cleared and rebuilt on every save), so a stale
    // Id from a customer's in-progress checkout must be treated as a real, reachable failure case.
    public int Id { get; set; }
    public int ProductItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public decimal Quantity { get; set; } = 1;
    public decimal StandaloneUnitPrice { get; set; }
    public List<ProductComboItemAlternativeDto> Alternatives { get; set; } = new();
}

public class ProductComboItemAlternativeDto
{
    public int ProductItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public decimal StandaloneUnitPrice { get; set; }

    /// <summary>Added to (or, if negative, subtracted from) the combo's ComboPrice when the
    /// customer picks this alternative instead of the slot's default product.</summary>
    public decimal PriceAdjustment { get; set; }
}
