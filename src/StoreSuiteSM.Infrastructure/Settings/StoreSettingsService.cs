using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Settings;

public class StoreSettingsService : IStoreSettingsService
{
    private const int SingletonId = 1;
    private readonly ApplicationDbContext _context;

    public StoreSettingsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<StoreSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        // Read-only and hit on every storefront page load (_Layout.cshtml) - no-tracking, and no
        // need to actually create the singleton row just to read it (unlike UpdateAsync below,
        // which needs a tracked entity to persist changes to).
        var entity = await _context.StoreSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == SingletonId, cancellationToken)
            ?? new StoreSettings();
        return new StoreSettingsDto
        {
            StoreName = entity.StoreName,
            StoreTagline = entity.StoreTagline,
            LogoUrl = entity.LogoUrl,
            WhatsAppBusinessNumber = entity.WhatsAppBusinessNumber,
            Address = entity.Address,
            Email = entity.Email,
            BusinessHours = entity.BusinessHours,
            HeroEyebrow = entity.HeroEyebrow,
            HeroHeadline = entity.HeroHeadline,
            HeroSubtext = entity.HeroSubtext,
            HeroButtonText = entity.HeroButtonText,
            HeroButtonLink = entity.HeroButtonLink,
            HeroImageUrl = entity.HeroImageUrl,
            TrustBarItems = entity.TrustBarItems,
            FeatureHighlights = entity.FeatureHighlights,
            InstagramUrl = entity.InstagramUrl,
            FacebookUrl = entity.FacebookUrl,
            YoutubeUrl = entity.YoutubeUrl,
            AboutTitle = entity.AboutTitle,
            AboutBody = entity.AboutBody,
            AboutImageUrl = entity.AboutImageUrl,
            StoreUrl = entity.StoreUrl,
            ShippingInfo = entity.ShippingInfo,
            ReturnsInfo = entity.ReturnsInfo,
            CareInstructions = entity.CareInstructions,
            OccasionTiles = entity.OccasionTiles,
            MobileEditorialEnabled = entity.MobileEditorialEnabled,
            MobileEditorialFirstEyebrow = entity.MobileEditorialFirstEyebrow,
            MobileEditorialFirstTitle = entity.MobileEditorialFirstTitle,
            MobileEditorialFirstButtonText = entity.MobileEditorialFirstButtonText,
            MobileEditorialFirstLink = entity.MobileEditorialFirstLink,
            MobileEditorialFirstImageUrl = entity.MobileEditorialFirstImageUrl,
            MobileEditorialSecondEyebrow = entity.MobileEditorialSecondEyebrow,
            MobileEditorialSecondTitle = entity.MobileEditorialSecondTitle,
            MobileEditorialSecondButtonText = entity.MobileEditorialSecondButtonText,
            MobileEditorialSecondLink = entity.MobileEditorialSecondLink,
            MobileEditorialSecondImageUrl = entity.MobileEditorialSecondImageUrl,
            GstEnabled = entity.GstEnabled,
            Gstin = entity.Gstin
        };
    }

    public async Task<ServiceResult> UpdateAsync(StoreSettingsDto dto)
    {
        var rawNumber = dto.WhatsAppBusinessNumber?.Trim();
        var number = string.IsNullOrEmpty(rawNumber)
            ? null
            : Regex.Replace(rawNumber, @"[\s\-\(\)\+]", "");

        if (!string.IsNullOrEmpty(number) && !Regex.IsMatch(number, @"^\d{10,15}$"))
        {
            return ServiceResult.Failure("Enter a valid 10–15 digit WhatsApp number with country code (e.g. 91XXXXXXXXXX).");
        }

        var entity = await GetOrCreateAsync();
        entity.StoreName = Clean(dto.StoreName);
        entity.StoreTagline = Clean(dto.StoreTagline);
        entity.LogoUrl = dto.LogoUrl;
        entity.WhatsAppBusinessNumber = string.IsNullOrEmpty(number) ? null : number;
        entity.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        entity.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
        entity.BusinessHours = string.IsNullOrWhiteSpace(dto.BusinessHours) ? null : dto.BusinessHours.Trim();
        entity.HeroEyebrow = string.IsNullOrWhiteSpace(dto.HeroEyebrow) ? null : dto.HeroEyebrow.Trim();
        entity.HeroHeadline = string.IsNullOrWhiteSpace(dto.HeroHeadline) ? null : dto.HeroHeadline.Trim();
        entity.HeroSubtext = string.IsNullOrWhiteSpace(dto.HeroSubtext) ? null : dto.HeroSubtext.Trim();
        entity.HeroButtonText = string.IsNullOrWhiteSpace(dto.HeroButtonText) ? null : dto.HeroButtonText.Trim();
        entity.HeroButtonLink = string.IsNullOrWhiteSpace(dto.HeroButtonLink) ? null : dto.HeroButtonLink.Trim();
        entity.HeroImageUrl = dto.HeroImageUrl;
        entity.TrustBarItems = string.IsNullOrWhiteSpace(dto.TrustBarItems) ? null : dto.TrustBarItems.Trim();
        entity.FeatureHighlights = string.IsNullOrWhiteSpace(dto.FeatureHighlights) ? null : dto.FeatureHighlights.Trim();
        entity.InstagramUrl = string.IsNullOrWhiteSpace(dto.InstagramUrl) ? null : dto.InstagramUrl.Trim();
        entity.FacebookUrl = string.IsNullOrWhiteSpace(dto.FacebookUrl) ? null : dto.FacebookUrl.Trim();
        entity.YoutubeUrl = string.IsNullOrWhiteSpace(dto.YoutubeUrl) ? null : dto.YoutubeUrl.Trim();
        entity.AboutTitle = string.IsNullOrWhiteSpace(dto.AboutTitle) ? null : dto.AboutTitle.Trim();
        entity.AboutBody = string.IsNullOrWhiteSpace(dto.AboutBody) ? null : dto.AboutBody.Trim();
        entity.AboutImageUrl = dto.AboutImageUrl;
        entity.StoreUrl = string.IsNullOrWhiteSpace(dto.StoreUrl) ? null : dto.StoreUrl.Trim();
        entity.ShippingInfo = string.IsNullOrWhiteSpace(dto.ShippingInfo) ? null : dto.ShippingInfo.Trim();
        entity.ReturnsInfo = string.IsNullOrWhiteSpace(dto.ReturnsInfo) ? null : dto.ReturnsInfo.Trim();
        entity.CareInstructions = string.IsNullOrWhiteSpace(dto.CareInstructions) ? null : dto.CareInstructions.Trim();
        entity.OccasionTiles = string.IsNullOrWhiteSpace(dto.OccasionTiles) ? null : dto.OccasionTiles.Trim();
        entity.MobileEditorialEnabled = dto.MobileEditorialEnabled;
        entity.MobileEditorialFirstEyebrow = Clean(dto.MobileEditorialFirstEyebrow);
        entity.MobileEditorialFirstTitle = Clean(dto.MobileEditorialFirstTitle);
        entity.MobileEditorialFirstButtonText = Clean(dto.MobileEditorialFirstButtonText);
        entity.MobileEditorialFirstLink = Clean(dto.MobileEditorialFirstLink);
        entity.MobileEditorialFirstImageUrl = dto.MobileEditorialFirstImageUrl;
        entity.MobileEditorialSecondEyebrow = Clean(dto.MobileEditorialSecondEyebrow);
        entity.MobileEditorialSecondTitle = Clean(dto.MobileEditorialSecondTitle);
        entity.MobileEditorialSecondButtonText = Clean(dto.MobileEditorialSecondButtonText);
        entity.MobileEditorialSecondLink = Clean(dto.MobileEditorialSecondLink);
        entity.MobileEditorialSecondImageUrl = dto.MobileEditorialSecondImageUrl;
        entity.GstEnabled = dto.GstEnabled;
        entity.Gstin = Clean(dto.Gstin)?.ToUpperInvariant();
        entity.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private async Task<StoreSettings> GetOrCreateAsync()
    {
        var entity = await _context.StoreSettings.FirstOrDefaultAsync(s => s.Id == SingletonId);
        if (entity is not null)
        {
            return entity;
        }

        entity = new StoreSettings { Id = SingletonId };
        _context.StoreSettings.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
