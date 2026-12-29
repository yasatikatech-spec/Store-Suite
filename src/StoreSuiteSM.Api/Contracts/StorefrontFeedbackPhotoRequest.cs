using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace StoreSuiteSM.Api.Contracts;

/// <summary>Photo and optional customer details submitted to the storefront feedback wall.</summary>
public sealed record StorefrontFeedbackPhotoRequest
{
    /// <summary>The customer's photo.</summary>
    [Required]
    public IFormFile? Photo { get; init; }

    /// <summary>An optional customer display name.</summary>
    [StringLength(200)]
    public string? CustomerName { get; init; }

    /// <summary>A required one-to-five star rating.</summary>
    [Required, Range(1, 5)]
    public int? Rating { get; init; }
}
