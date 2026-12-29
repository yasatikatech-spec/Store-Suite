using Microsoft.AspNetCore.Http;

namespace StoreSuiteSM.Application.Interfaces;

public interface ICloudinaryImageService
{
    bool IsConfigured { get; }
    Task<string> UploadAsync(IFormFile file, string folder = "yasatika-styles/products");

    /// <summary>Derives the Cloudinary public_id from a URL this service generated. Null if the
    /// URL doesn't match that shape (e.g. it isn't one of our own Cloudinary uploads).</summary>
    string? ExtractPublicId(string url);

    /// <summary>Best-effort delete: swallows failures so a Cloudinary hiccup never blocks the
    /// caller's actual save/delete action in the app.</summary>
    Task DeleteAsync(string publicId);

    /// <summary>Every asset currently stored under this app's Cloudinary folder tree, paginated
    /// internally via the Search API.</summary>
    Task<IReadOnlyList<CloudinaryAsset>> ListAllAsync();
}

public record CloudinaryAsset(string PublicId, string Url);
