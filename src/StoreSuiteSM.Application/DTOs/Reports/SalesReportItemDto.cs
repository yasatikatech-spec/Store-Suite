using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs.Reports;

public class SalesReportItemDto
{
    public int SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalItems { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal ReturnedAmount { get; set; }
    public decimal ExpenseAmount { get; set; }
    public decimal NetAmount => TotalAmount + DeliveryCharge - ReturnedAmount - ExpenseAmount;

    public PaymentStatus PaymentStatus { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public decimal? BalanceAmount { get; set; }
}
