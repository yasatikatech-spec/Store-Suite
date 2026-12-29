namespace StoreSuiteSM.Api.Services;

public interface IProductImageCleanupService
{
    Task<bool> IsUrlInUseAsync(string url);
    Task DeleteIfUnusedAsync(string? url);
    Task<MediaCleanupReport> BuildReportAsync();
    Task<bool> RemoveProductImageAsync(int productImageId);
    Task<bool> ClearCategoryImageAsync(int categoryId);
    Task<bool> ClearComboImageAsync(int comboId);
}

public record OrphanedImageInfo(string PublicId, string Url);
public record InactiveProductImageInfo(int ProductImageId, int ProductItemId, string ProductName, string Url);
public record InactiveCategoryImageInfo(int CategoryId, string CategoryName, string Url);
public record InactiveBannerImageInfo(int BannerId, string Url);
public record InactiveComboImageInfo(int ComboId, string ComboName, string Url);

public record MediaCleanupReport(
    IReadOnlyList<OrphanedImageInfo> Orphaned,
    IReadOnlyList<InactiveProductImageInfo> InactiveProductImages,
    IReadOnlyList<InactiveCategoryImageInfo> InactiveCategoryImages,
    IReadOnlyList<InactiveBannerImageInfo> InactiveBannerImages,
    IReadOnlyList<InactiveComboImageInfo> InactiveComboImages);
