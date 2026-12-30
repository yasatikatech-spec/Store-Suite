using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class Sale : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; } = DateTime.UtcNow;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Received;
    public DateTime? FollowUpDate { get; set; }
    public decimal? BalanceAmount { get; set; }

    // How the customer paid (or is paying off the balance) - tracked for reconciliation on the
    // Payment Report, same idea as PurchaseOrder.PaymentMethod on the supplier side.
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    // What the customer pays for delivery, on top of the products - real revenue collected from
    // them, distinct from a Sale Expense (what the business itself pays out, e.g. to a courier,
    // which reduces profit). This only ever adds to what's charged; it never touches Expenses.
    public decimal DeliveryCharge { get; set; }

    public decimal TotalAmount => Items.Sum(i => i.LineTotal);
    public decimal TotalTaxAmount => Items.Sum(i => i.TaxAmount);
    // Rounded off against (items + tax + delivery) together, not items alone - otherwise adding a
    // delivery charge after rounding could leave GrandTotal fractional again.
    private decimal SubtotalWithDelivery => TotalAmount + TotalTaxAmount + DeliveryCharge;
    public decimal RoundOffAmount => Math.Round(SubtotalWithDelivery, MidpointRounding.AwayFromZero) - SubtotalWithDelivery;
    public decimal GrandTotal => SubtotalWithDelivery + RoundOffAmount;
}
