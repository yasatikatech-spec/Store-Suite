namespace StoreSuiteSM.Domain.Entities;

public class ProductReview : BaseEntity
{
    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;

    // Never shown on the storefront until an admin approves it - there's no customer login to
    // gate submissions, so approval is the only spam/abuse checkpoint.
    public bool IsApproved { get; set; }
    // Curated by admin from already-approved reviews to appear in the Home page testimonial strip.
    public bool IsFeatured { get; set; }
}
