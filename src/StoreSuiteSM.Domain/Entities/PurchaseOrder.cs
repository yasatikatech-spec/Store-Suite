using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class PurchaseOrder : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public string? PurchaseInvoiceNumber { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;

    // Whether WE have paid the supplier for this order - separate from PartnerShares, which is
    // about how partners internally funded their piece of it, not whether the supplier was paid.
    public SupplierPaymentStatus PaymentStatus { get; set; } = SupplierPaymentStatus.Unpaid;
    public DateTime? FollowUpDate { get; set; }
    public decimal? BalanceAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
    public ICollection<PurchaseOrderPartner> PartnerShares { get; set; } = new List<PurchaseOrderPartner>();
    public ICollection<PurchaseReturn> Returns { get; set; } = new List<PurchaseReturn>();

    public decimal TotalAmount => Items.Sum(i => i.LineTotal);
    public decimal TotalTaxAmount => Items.Sum(i => i.TaxAmount);
    public decimal GrandTotal => TotalAmount + TotalTaxAmount;
}
