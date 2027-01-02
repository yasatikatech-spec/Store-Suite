using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class VariantSerial : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }

    public int ProductVariantId { get; set; }
    public ProductVariant ProductVariant { get; set; } = null!;

    public int? ProductBatchId { get; set; }
    public ProductBatch? ProductBatch { get; set; }

    public int? PurchaseOrderItemId { get; set; }
    public PurchaseOrderItem? PurchaseOrderItem { get; set; }

    public int? SaleItemId { get; set; }
    public SaleItem? SaleItem { get; set; }

    public string SerialNumber { get; set; } = string.Empty;
    public VariantSerialStatus Status { get; set; } = VariantSerialStatus.InStock;
}
