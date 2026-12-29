using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Services;

public sealed class ProductImageCleanupService(
    ApplicationDbContext dbContext,
    ICloudinaryImageService cloudinaryImageService) : IProductImageCleanupService
{
    public async Task<bool> IsUrlInUseAsync(string url)
    {
        if (string.IsNullOrEmpty(url)) return false;

        return await dbContext.ProductImages.AnyAsync(i => i.ImageUrl == url)
            || await dbContext.Categories.AnyAsync(c => c.ImageUrl == url)
            || await dbContext.Banners.AnyAsync(b => b.ImageUrl == url)
            || await dbContext.ProductCombos.AnyAsync(c => c.ImageUrl == url)
            || await dbContext.StoreSettings.AnyAsync(s =>
                s.LogoUrl == url || s.HeroImageUrl == url || s.AboutImageUrl == url
                || s.MobileEditorialFirstImageUrl == url || s.MobileEditorialSecondImageUrl == url);
    }

    public async Task DeleteIfUnusedAsync(string? url)
    {
        if (string.IsNullOrEmpty(url) || await IsUrlInUseAsync(url)) return;

        var publicId = cloudinaryImageService.ExtractPublicId(url);
        if (publicId is not null)
        {
            await cloudinaryImageService.DeleteAsync(publicId);
        }
    }

    public async Task<MediaCleanupReport> BuildReportAsync()
    {
        var allAssets = await cloudinaryImageService.ListAllAsync();
        var inUseUrls = await GetAllInUseUrlsAsync();

        var orphaned = allAssets
            .Where(asset => !inUseUrls.Any(url => url.Contains(asset.PublicId, StringComparison.Ordinal)))
            .Select(asset => new OrphanedImageInfo(asset.PublicId, asset.Url))
            .ToList();

        var inactiveProductImages = await dbContext.ProductImages
            .Where(i => !i.ProductItem.IsActive)
            .Select(i => new InactiveProductImageInfo(i.Id, i.ProductItemId, i.ProductItem.Name, i.ImageUrl))
            .ToListAsync();

        var inactiveCategoryImages = await dbContext.Categories
            .Where(c => !c.IsActive && c.ImageUrl != null)
            .Select(c => new InactiveCategoryImageInfo(c.Id, c.Name, c.ImageUrl!))
            .ToListAsync();

        var inactiveBannerImages = await dbContext.Banners
            .Where(b => !b.IsActive)
            .Select(b => new InactiveBannerImageInfo(b.Id, b.ImageUrl))
            .ToListAsync();

        var inactiveComboImages = await dbContext.ProductCombos
            .Where(c => !c.IsActive && c.ImageUrl != null)
            .Select(c => new InactiveComboImageInfo(c.Id, c.Name, c.ImageUrl!))
            .ToListAsync();

        return new MediaCleanupReport(orphaned, inactiveProductImages, inactiveCategoryImages, inactiveBannerImages, inactiveComboImages);
    }

    public async Task<bool> RemoveProductImageAsync(int productImageId)
    {
        var image = await dbContext.ProductImages.FindAsync(productImageId);
        if (image is null) return false;

        var url = image.ImageUrl;
        dbContext.ProductImages.Remove(image);
        await dbContext.SaveChangesAsync();
        await DeleteIfUnusedAsync(url);
        return true;
    }

    public async Task<bool> ClearCategoryImageAsync(int categoryId)
    {
        var category = await dbContext.Categories.FindAsync(categoryId);
        if (category?.ImageUrl is null) return false;

        var url = category.ImageUrl;
        category.ImageUrl = null;
        await dbContext.SaveChangesAsync();
        await DeleteIfUnusedAsync(url);
        return true;
    }

    public async Task<bool> ClearComboImageAsync(int comboId)
    {
        var combo = await dbContext.ProductCombos.FindAsync(comboId);
        if (combo?.ImageUrl is null) return false;

        var url = combo.ImageUrl;
        combo.ImageUrl = null;
        await dbContext.SaveChangesAsync();
        await DeleteIfUnusedAsync(url);
        return true;
    }

    private async Task<List<string>> GetAllInUseUrlsAsync()
    {
        var urls = new List<string>();
        urls.AddRange(await dbContext.ProductImages.Select(i => i.ImageUrl).ToListAsync());
        urls.AddRange(await dbContext.Categories.Where(c => c.ImageUrl != null).Select(c => c.ImageUrl!).ToListAsync());
        urls.AddRange(await dbContext.Banners.Select(b => b.ImageUrl).ToListAsync());
        urls.AddRange(await dbContext.ProductCombos.Where(c => c.ImageUrl != null).Select(c => c.ImageUrl!).ToListAsync());

        var settings = await dbContext.StoreSettings.FirstOrDefaultAsync();
        if (settings?.LogoUrl is not null) urls.Add(settings.LogoUrl);
        if (settings?.HeroImageUrl is not null) urls.Add(settings.HeroImageUrl);
        if (settings?.AboutImageUrl is not null) urls.Add(settings.AboutImageUrl);
        if (settings?.MobileEditorialFirstImageUrl is not null) urls.Add(settings.MobileEditorialFirstImageUrl);
        if (settings?.MobileEditorialSecondImageUrl is not null) urls.Add(settings.MobileEditorialSecondImageUrl);

        return urls;
    }
}
