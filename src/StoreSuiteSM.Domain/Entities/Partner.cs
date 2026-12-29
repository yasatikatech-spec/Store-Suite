namespace StoreSuiteSM.Domain.Entities;

public class Partner : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// The percentage this active partner contributes to a new purchase when the default
    /// purchase-share settings are applied. Purchase orders can still override it.
    /// </summary>
    public decimal DefaultPurchaseSharePercentage { get; set; }

    /// <summary>AspNetUsers.Id of the login account backing this partner. Nullable only to
    /// preserve partners created before every partner was required to have a login.</summary>
    public string? UserId { get; set; }
}
