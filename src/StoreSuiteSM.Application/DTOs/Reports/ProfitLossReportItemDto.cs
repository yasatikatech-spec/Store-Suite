namespace StoreSuiteSM.Application.DTOs.Reports;

public class ProfitLossReportItemDto
{
    public int SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal Expenses { get; set; }
    public decimal Profit => Revenue - Cost - Expenses;
}
