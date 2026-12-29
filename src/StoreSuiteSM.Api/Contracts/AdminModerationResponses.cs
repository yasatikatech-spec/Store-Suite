namespace StoreSuiteSM.Api.Contracts;

/// <summary>A customer review available for admin moderation.</summary>
public sealed record AdminReviewResponse(
    int Id,
    int ProductItemId,
    string ProductName,
    string CustomerName,
    int Rating,
    string Comment,
    bool IsApproved,
    bool IsFeatured,
    DateTimeOffset CreatedAt);

/// <summary>A page of customer reviews.</summary>
public sealed record AdminReviewPageResponse(
    IReadOnlyList<AdminReviewResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>A customer photo available for admin curation.</summary>
public sealed record AdminFeedbackPhotoResponse(
    int Id,
    string ImageUrl,
    string? CustomerName,
    int? Rating,
    bool IsFeatured,
    DateTimeOffset CreatedAt);

/// <summary>A product's pending restock-notification requests.</summary>
public sealed record AdminStockAlertGroupResponse(
    int ProductItemId,
    string ProductName,
    IReadOnlyList<AdminStockAlertResponse> Requests);

/// <summary>A customer contact waiting for a manual restock notification.</summary>
public sealed record AdminStockAlertResponse(int Id, string ContactValue, DateTimeOffset CreatedAt);

/// <summary>Whether a review or customer photo should be featured on the storefront.</summary>
public sealed record SetAdminFeaturedRequest(bool IsFeatured);
