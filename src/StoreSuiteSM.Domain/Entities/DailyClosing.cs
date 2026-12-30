namespace StoreSuiteSM.Domain.Entities;

public class DailyClosing : BaseEntity
{
    public DateTime ClosingDate { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal CountedCash { get; set; }
    public decimal Difference { get; set; }
    public string? Notes { get; set; }
    public string ClosedByUsername { get; set; } = string.Empty;
}
