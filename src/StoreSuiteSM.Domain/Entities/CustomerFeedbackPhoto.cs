namespace StoreSuiteSM.Domain.Entities;

// A photo a customer takes in-store with the branded feedback frame and uploads for the admin
// to review - purely a photo (no rating/comment), distinct from ProductReview.
public class CustomerFeedbackPhoto : BaseEntity
{
    public string ImageUrl { get; set; } = string.Empty;

    // Curated by admin - only featured photos scroll in the Home page marquee. Off by default
    // since there's no moderation gate on submission (no customer login), same reasoning as
    // ProductReview.IsApproved/IsFeatured.
    public bool IsFeatured { get; set; }

    // Optional - the photo booth has no login, and requiring a name would just suppress
    // submissions. Falls back to a generic label wherever it's displayed.
    public string? CustomerName { get; set; }

    // Nullable only to carry the handful of photos submitted before this field existed - the
    // storefront form itself requires picking 1-5 for every new submission.
    public int? Rating { get; set; }
}
