using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/settings")]
public sealed class AdminSettingsController(
    IStoreSettingsService storeSettingsService,
    ICloudinaryImageService imageService,
    IProductImageCleanupService imageCleanupService,
    IRolePermissionService rolePermissionService,
    ITenantContext tenantContext,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StoreSettingsDto>> Get()
    {
        if (!await HasAccessAsync()) return Forbid();
        var settings = await storeSettingsService.GetAsync();
        if (string.IsNullOrWhiteSpace(settings.StoreUrl))
        {
            var defaultUrl = StorefrontUrlHelper.ResolveDefaultStoreUrl(
                configuration,
                tenantContext.CurrentTenant,
                Request.Headers.Origin.FirstOrDefault());
            if (!string.IsNullOrWhiteSpace(defaultUrl))
            {
                settings.StoreUrl = defaultUrl;
                await storeSettingsService.UpdateAsync(settings);
            }
        }
        return Ok(settings);
    }

    [HttpGet("default-store-url")]
    public async Task<ActionResult<object>> GetDefaultStoreUrl()
    {
        if (!await HasAccessAsync()) return Forbid();
        var url = StorefrontUrlHelper.ResolveDefaultStoreUrl(
            configuration,
            tenantContext.CurrentTenant,
            Request.Headers.Origin.FirstOrDefault());
        return Ok(new { url });
    }

    [HttpPut]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<StoreSettingsDto>> Update([FromForm] StoreSettingsForm form)
    {
        if (!await HasAccessAsync()) return Forbid();

        var current = await storeSettingsService.GetAsync();

        var logoUrl = await ResolveImageAsync(form.LogoFile, form.RemoveLogo, current.LogoUrl, "storesuite/logo");
        if (logoUrl.Error is not null) return Problem(statusCode: 400, title: "Image upload not configured", detail: logoUrl.Error);

        var heroImageUrl = await ResolveImageAsync(form.HeroImageFile, false, current.HeroImageUrl, "storesuite/hero");
        if (heroImageUrl.Error is not null) return Problem(statusCode: 400, title: "Image upload not configured", detail: heroImageUrl.Error);

        var aboutImageUrl = await ResolveImageAsync(form.AboutImageFile, form.RemoveAboutImage, current.AboutImageUrl, "storesuite/about");
        if (aboutImageUrl.Error is not null) return Problem(statusCode: 400, title: "Image upload not configured", detail: aboutImageUrl.Error);

        var firstEditorialUrl = await ResolveImageAsync(form.MobileEditorialFirstImageFile, false, current.MobileEditorialFirstImageUrl, "storesuite/mobile-editorial/first");
        if (firstEditorialUrl.Error is not null) return Problem(statusCode: 400, title: "Image upload not configured", detail: firstEditorialUrl.Error);

        var secondEditorialUrl = await ResolveImageAsync(form.MobileEditorialSecondImageFile, false, current.MobileEditorialSecondImageUrl, "storesuite/mobile-editorial/second");
        if (secondEditorialUrl.Error is not null) return Problem(statusCode: 400, title: "Image upload not configured", detail: secondEditorialUrl.Error);

        var result = await storeSettingsService.UpdateAsync(new StoreSettingsDto
        {
            StoreName = form.StoreName,
            StoreTagline = form.StoreTagline,
            LogoUrl = logoUrl.Url,
            StoreUrl = form.StoreUrl,
            WhatsAppBusinessNumber = form.WhatsAppBusinessNumber,
            Address = form.Address,
            Email = form.Email,
            BusinessHours = form.BusinessHours,
            HeroEyebrow = form.HeroEyebrow,
            HeroHeadline = form.HeroHeadline,
            HeroSubtext = form.HeroSubtext,
            HeroButtonText = form.HeroButtonText,
            HeroButtonLink = form.HeroButtonLink,
            HeroImageUrl = heroImageUrl.Url,
            TrustBarItems = form.TrustBarItems,
            FeatureHighlights = form.FeatureHighlights,
            InstagramUrl = form.InstagramUrl,
            FacebookUrl = form.FacebookUrl,
            YoutubeUrl = form.YoutubeUrl,
            AboutTitle = form.AboutTitle,
            AboutBody = form.AboutBody,
            AboutImageUrl = aboutImageUrl.Url,
            ShippingInfo = form.ShippingInfo,
            ReturnsInfo = form.ReturnsInfo,
            CareInstructions = form.CareInstructions,
            OccasionTiles = form.OccasionTiles,
            MobileEditorialEnabled = form.MobileEditorialEnabled,
            MobileEditorialFirstEyebrow = form.MobileEditorialFirstEyebrow,
            MobileEditorialFirstTitle = form.MobileEditorialFirstTitle,
            MobileEditorialFirstButtonText = form.MobileEditorialFirstButtonText,
            MobileEditorialFirstLink = form.MobileEditorialFirstLink,
            MobileEditorialFirstImageUrl = firstEditorialUrl.Url,
            MobileEditorialSecondEyebrow = form.MobileEditorialSecondEyebrow,
            MobileEditorialSecondTitle = form.MobileEditorialSecondTitle,
            MobileEditorialSecondButtonText = form.MobileEditorialSecondButtonText,
            MobileEditorialSecondLink = form.MobileEditorialSecondLink,
            MobileEditorialSecondImageUrl = secondEditorialUrl.Url,
            GstEnabled = form.GstEnabled,
            Gstin = form.Gstin
        });

        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(await storeSettingsService.GetAsync());
    }

    private async Task<(string? Url, string? Error)> ResolveImageAsync(
        IFormFile? file, bool remove, string? existingUrl, string folder)
    {
        if (file is not null)
        {
            if (!imageService.IsConfigured)
            {
                return (null, "Image upload isn't configured yet. Set up Cloudinary first.");
            }
            var uploaded = await imageService.UploadAsync(file, folder);
            await imageCleanupService.DeleteIfUnusedAsync(existingUrl);
            return (uploaded, null);
        }

        if (remove)
        {
            await imageCleanupService.DeleteIfUnusedAsync(existingUrl);
            return (null, null);
        }

        return (existingUrl, null);
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Roles);

    public sealed class StoreSettingsForm
    {
        public string StoreName { get; set; } = string.Empty;
        public string? StoreTagline { get; set; }
        public string? StoreUrl { get; set; }
        public string? WhatsAppBusinessNumber { get; set; }
        public string? Address { get; set; }
        public string? Email { get; set; }
        public string? BusinessHours { get; set; }
        public string? HeroEyebrow { get; set; }
        public string? HeroHeadline { get; set; }
        public string? HeroSubtext { get; set; }
        public string? HeroButtonText { get; set; }
        public string? HeroButtonLink { get; set; }
        public string? TrustBarItems { get; set; }
        public string? FeatureHighlights { get; set; }
        public string? InstagramUrl { get; set; }
        public string? FacebookUrl { get; set; }
        public string? YoutubeUrl { get; set; }
        public string? AboutTitle { get; set; }
        public string? AboutBody { get; set; }
        public string? ShippingInfo { get; set; }
        public string? ReturnsInfo { get; set; }
        public string? CareInstructions { get; set; }
        public string? OccasionTiles { get; set; }
        public bool MobileEditorialEnabled { get; set; }
        public string? MobileEditorialFirstEyebrow { get; set; }
        public string? MobileEditorialFirstTitle { get; set; }
        public string? MobileEditorialFirstButtonText { get; set; }
        public string? MobileEditorialFirstLink { get; set; }
        public string? MobileEditorialSecondEyebrow { get; set; }
        public string? MobileEditorialSecondTitle { get; set; }
        public string? MobileEditorialSecondButtonText { get; set; }
        public string? MobileEditorialSecondLink { get; set; }
        public bool GstEnabled { get; set; }
        public string? Gstin { get; set; }
        public bool RemoveLogo { get; set; }
        public bool RemoveAboutImage { get; set; }
        public IFormFile? LogoFile { get; set; }
        public IFormFile? HeroImageFile { get; set; }
        public IFormFile? AboutImageFile { get; set; }
        public IFormFile? MobileEditorialFirstImageFile { get; set; }
        public IFormFile? MobileEditorialSecondImageFile { get; set; }
    }
}
