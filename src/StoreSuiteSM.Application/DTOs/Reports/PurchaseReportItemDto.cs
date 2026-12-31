using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs.Reports;

public class PurchaseReportItemDto
{
    public int PurchaseOrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public PurchaseOrderStatus Status { get; set; }
    public decimal TotalItems { get; set; }
    public decimal TotalAmount { get; set; }
}
