namespace StoreSuiteSM.Domain.Entities;

public class ProductItem : BaseEntity
{
    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int ProductTypeId { get; set; }
    public ProductType ProductType { get; set; } = null!;

    public int ReorderLevel { get; set; }
    public decimal GstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;

    // Storefront-facing fields, set by the admin separately from internal batch cost/pricing.
    public decimal? StorefrontPrice { get; set; }
    // "Original" price shown struck-through on Special Offers when higher than StorefrontPrice —
    // no separate on-offer flag needed, the comparison itself is the signal (Shopify-style).
    public decimal? CompareAtPrice { get; set; }
    public bool IsPublishedOnline { get; set; }
    // Shown in the Home page's "Our Bestsellers" row when true.
    public bool IsFeatured { get; set; }
    // Admin override: treated as out of stock storefront-side regardless of real batch stock,
    // without touching actual inventory counts. Never affects in-person Sales/Purchase
    // Orders/Sale Estimations - those work off real stock only.
    public bool IsMarkedOutOfStock { get; set; }

    public ICollection<ProductItemAttributeValue> AttributeValues { get; set; } = new List<ProductItemAttributeValue>();
    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
    public ICollection<ProductBatch> Batches { get; set; } = new List<ProductBatch>();
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<ProductReview> Reviews { get; set; } = new List<ProductReview>();
}
