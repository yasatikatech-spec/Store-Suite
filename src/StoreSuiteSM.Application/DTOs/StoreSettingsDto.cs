namespace StoreSuiteSM.Application.DTOs;

public class StoreSettingsDto
{
    public string? StoreName { get; set; }
    public string? StoreTagline { get; set; }
    public string? LogoUrl { get; set; }

    public string? WhatsAppBusinessNumber { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? BusinessHours { get; set; }

    public string? HeroEyebrow { get; set; }
    public string? HeroHeadline { get; set; }
    public string? HeroSubtext { get; set; }
    public string? HeroButtonText { get; set; }
    public string? HeroButtonLink { get; set; }
    public string? HeroImageUrl { get; set; }

    public string? TrustBarItems { get; set; }

    public string? FeatureHighlights { get; set; }
    public string? InstagramUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? YoutubeUrl { get; set; }

    public string? AboutTitle { get; set; }
    public string? AboutBody { get; set; }
    public string? AboutImageUrl { get; set; }

    public string? StoreUrl { get; set; }

    public string? ShippingInfo { get; set; }
    public string? ReturnsInfo { get; set; }
    public string? CareInstructions { get; set; }

    public string? OccasionTiles { get; set; }

    public bool MobileEditorialEnabled { get; set; }
    public string? MobileEditorialFirstEyebrow { get; set; }
    public string? MobileEditorialFirstTitle { get; set; }
    public string? MobileEditorialFirstButtonText { get; set; }
    public string? MobileEditorialFirstLink { get; set; }
    public string? MobileEditorialFirstImageUrl { get; set; }
    public string? MobileEditorialSecondEyebrow { get; set; }
    public string? MobileEditorialSecondTitle { get; set; }
    public string? MobileEditorialSecondButtonText { get; set; }
    public string? MobileEditorialSecondLink { get; set; }
    public string? MobileEditorialSecondImageUrl { get; set; }

    public bool GstEnabled { get; set; }
    public string? Gstin { get; set; }
}
