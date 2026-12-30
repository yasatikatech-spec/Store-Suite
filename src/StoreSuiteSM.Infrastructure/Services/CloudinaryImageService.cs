using System.Text.RegularExpressions;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Infrastructure.Services;

public partial class CloudinaryImageService : ICloudinaryImageService
{
    private const string DefaultRootFolder = "storesuite";
    private readonly Cloudinary? _cloudinary;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<CloudinaryImageService> _logger;

    public CloudinaryImageService(
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CloudinaryImageService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        var cloudName = configuration["Cloudinary:CloudName"];
        var apiKey = configuration["Cloudinary:ApiKey"];
        var apiSecret = configuration["Cloudinary:ApiSecret"];

        if (!string.IsNullOrEmpty(cloudName) && !string.IsNullOrEmpty(apiKey) && !string.IsNullOrEmpty(apiSecret))
        {
            _cloudinary = new Cloudinary(new Account(cloudName, apiKey, apiSecret));
        }
    }

    public bool IsConfigured => _cloudinary is not null;

    private string GetTenantRootFolder()
    {
        var slug = _httpContextAccessor.HttpContext?.RequestServices
            .GetService<ITenantContext>()?.CurrentTenant?.Slug;
        return string.IsNullOrWhiteSpace(slug) ? DefaultRootFolder : slug;
    }

    private string ResolveFolder(string folder)
    {
        var root = GetTenantRootFolder();
        if (string.Equals(root, DefaultRootFolder, StringComparison.Ordinal))
        {
            return folder;
        }

        if (folder.StartsWith($"{DefaultRootFolder}/", StringComparison.OrdinalIgnoreCase))
        {
            return $"{root}/{folder[(DefaultRootFolder.Length + 1)..]}";
        }

        if (string.Equals(folder, DefaultRootFolder, StringComparison.OrdinalIgnoreCase))
        {
            return root;
        }

        return folder.StartsWith($"{root}/", StringComparison.OrdinalIgnoreCase)
            ? folder
            : $"{root}/{folder.TrimStart('/')}";
    }

    public async Task<string> UploadAsync(IFormFile file, string folder = "storesuite/products")
    {
        if (_cloudinary is null)
        {
            throw new InvalidOperationException("Cloudinary is not configured. Set Cloudinary:CloudName/ApiKey/ApiSecret.");
        }

        var targetFolder = ResolveFolder(folder);
        await using var stream = file.OpenReadStream();
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Folder = targetFolder,
            // WebP at equivalent visual quality runs 25-35% smaller than JPEG/PNG and has
            // universal browser support today, so it's forced as the actual stored format (not
            // just a delivery-time hint) rather than left to fetch_format's per-viewer guess.
            Format = "webp",
            // Applied as an incoming transformation, so the compressed/resized result is what's
            // actually stored (not just an extra cached derivative) - keeps Cloudinary storage/
            // bandwidth usage down. "limit" only downsizes oversized photos (e.g. straight off a
            // phone) and never upscales smaller ones. 1600px is already sharp at typical web/
            // retina display sizes for this storefront's largest images (the home hero banner).
            // "auto:eco" trades a little more size for the same perceptual quality than the
            // default "auto:good" - the right tradeoff when the priority is storage/bandwidth.
            Transformation = new Transformation()
                .Width(1600).Height(1600).Crop("limit")
                .Quality("auto:eco")
        };

        var result = await _cloudinary.UploadAsync(uploadParams);
        if (result.Error is not null)
        {
            throw new InvalidOperationException($"Image upload failed: {result.Error.Message}");
        }

        return result.SecureUrl.ToString();
    }

    // Matches the shape UploadAsync always produces: .../upload/[v<version>/]<public_id>.<ext>
    // No delivery-time transformation segments ever appear here since Format/Transformation
    // above are applied at upload time (baked into the stored asset), not appended per-request.
    [GeneratedRegex(@"/upload/(?:v\d+/)?(.+)\.\w+$")]
    private static partial Regex PublicIdRegex();

    public string? ExtractPublicId(string url)
    {
        var match = PublicIdRegex().Match(url);
        return match.Success ? match.Groups[1].Value : null;
    }

    public async Task DeleteAsync(string publicId)
    {
        if (_cloudinary is null)
        {
            return;
        }

        try
        {
            var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId));
            if (result.Result is not ("ok" or "not found"))
            {
                _logger.LogWarning("Cloudinary delete for {PublicId} returned {Result}", publicId, result.Result);
            }
        }
        catch (Exception ex)
        {
            // Best-effort: reclaiming storage must never take down the caller's actual save/delete.
            _logger.LogWarning(ex, "Cloudinary delete failed for {PublicId}", publicId);
        }
    }

    public async Task<IReadOnlyList<CloudinaryAsset>> ListAllAsync()
    {
        var assets = new List<CloudinaryAsset>();
        if (_cloudinary is null)
        {
            return assets;
        }

        var rootFolder = GetTenantRootFolder();
        string? cursor = null;
        do
        {
            var search = _cloudinary.Search()
                .Expression($"folder:{rootFolder}/*")
                .MaxResults(500);
            if (cursor is not null)
            {
                search = search.NextCursor(cursor);
            }

            var page = await search.ExecuteAsync();
            foreach (var resource in page.Resources)
            {
                assets.Add(new CloudinaryAsset(resource.PublicId, resource.SecureUrl));
            }

            cursor = page.NextCursor;
        } while (cursor is not null);

        return assets;
    }
}
