namespace StoreSuiteSM.Domain.Entities;

// Single-row table (always Id=1) for storefront-wide settings the admin manages directly,
// instead of developer-edited config files.
public class StoreSettings : BaseEntity
{
    public string? StoreName { get; set; }
    public string? StoreTagline { get; set; }
    public string? LogoUrl { get; set; }

    public string? WhatsAppBusinessNumber { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? BusinessHours { get; set; }

    // Home page hero banner — the full-bleed image + copy above the fold.
    public string? HeroEyebrow { get; set; }
    public string? HeroHeadline { get; set; }
    public string? HeroSubtext { get; set; }
    public string? HeroButtonText { get; set; }
    public string? HeroButtonLink { get; set; }
    public string? HeroImageUrl { get; set; }

    // Newline-separated short badge phrases shown as a scrolling trust bar under the Home hero
    // (e.g. "Premium Fabrics", "Anti-Tarnish Guarantee", "Free Shipping").
    public string? TrustBarItems { get; set; }

    // Newline-separated short highlights shown as icon badges in the last section of the Home
    // page (e.g. "Free Shipping", "Good Quality", "Secure Payments") - distinct from
    // TrustBarItems, which scrolls at the top instead.
    public string? FeatureHighlights { get; set; }

    // Social links shown alongside FeatureHighlights in that same closing Home page section.
    // Null/empty hides that platform's icon rather than showing a dead link.
    public string? InstagramUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? YoutubeUrl { get; set; }

    // Storefront's About page — brand story copy plus an optional photo.
    public string? AboutTitle { get; set; }
    public string? AboutBody { get; set; }
    public string? AboutImageUrl { get; set; }

    // Public URL of the deployed Yasatika Store (storefront) app — shown as a link on the
    // admin Dashboard so the shop owner can jump straight to the live site.
    public string? StoreUrl { get; set; }

    // Store-wide policy copy shown in the expandable info accordion on every product page
    // (Product/Details) — not per-product, so this lives here rather than on ProductItem.
    public string? ShippingInfo { get; set; }
    public string? ReturnsInfo { get; set; }
    public string? CareInstructions { get; set; }

    // Newline-separated "Category Name:Occasion Label" pairs driving the Home page's "Shop by
    // Occasion" section (e.g. "Necklace:Bridal Edit") - matched by category name, not id, so the
    // shop owner never has to type a raw database id. See HomeController.ParseOccasionTiles.
    public string? OccasionTiles { get; set; }

    // The two editorial collection cards shown on the mobile Home page. These intentionally use
    // their own copy/images/links rather than inheriting the first two categories, so campaigns
    // can be changed without reordering the shop navigation.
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
