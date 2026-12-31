namespace StoreSuiteSM.Application.DTOs.Reports;

public class StockReportItemDto
{
    public int ProductItemId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal QuantityInStock { get; set; }
    public int ReorderLevel { get; set; }

    /// <summary>Weighted average across remaining batch quantities — not a single stored price.</summary>
    public decimal AvgUnitPrice { get; set; }
    public decimal StockValue { get; set; }
    public bool IsBelowReorderLevel { get; set; }
}
