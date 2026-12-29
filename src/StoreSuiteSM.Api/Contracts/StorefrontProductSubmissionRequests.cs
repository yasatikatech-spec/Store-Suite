using System.ComponentModel.DataAnnotations;

namespace StoreSuiteSM.Api.Contracts;

/// <summary>Customer review submitted for a storefront product.</summary>
public sealed record StorefrontReviewRequest
{
    /// <summary>The reviewer's display name.</summary>
    [Required, StringLength(100)]
    public required string CustomerName { get; init; }

    /// <summary>The review rating from one to five stars.</summary>
    [Range(1, 5)]
    public int Rating { get; init; }

    /// <summary>The review text.</summary>
    [Required, StringLength(1000)]
    public required string Comment { get; init; }

    /// <summary>Spam-trap field; non-empty submissions are silently accepted and discarded.</summary>
    public string? Honeypot { get; init; }
}

/// <summary>Contact detail for a customer requesting an out-of-stock notification.</summary>
public sealed record StorefrontStockNotificationRequest
{
    /// <summary>The WhatsApp number where the customer can be notified.</summary>
    [Required, StringLength(30)]
    public required string Contact { get; init; }
}

/// <summary>Confirmation returned after a storefront submission.</summary>
public sealed record StorefrontSubmissionResponse(string Message);
