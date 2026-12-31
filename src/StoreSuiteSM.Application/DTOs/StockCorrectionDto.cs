namespace StoreSuiteSM.Application.DTOs;

public class StockCorrectionDto
{
    public int Id { get; set; }
    public int ProductBatchId { get; set; }
    public int ProductItemId { get; set; }
    public string ProductItemSku { get; set; } = string.Empty;
    public string ProductItemName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;

    public DateTime CorrectionDate { get; set; }
    public decimal QuantityDelta { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>The batch's QuantityRemaining as of right now (not a historical snapshot) - for
    /// display context on the history list.</summary>
    public decimal QuantityAfter { get; set; }
}

/// <summary>What the Create form submits. QuantityDelta is already signed (Increase/Decrease is a
/// form-only concept - see StockCorrectionViewModel) by the time it reaches here.</summary>
public class CreateStockCorrectionDto
{
    public int ProductBatchId { get; set; }
    public decimal QuantityDelta { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CorrectionDate { get; set; } = DateTime.UtcNow;
}
