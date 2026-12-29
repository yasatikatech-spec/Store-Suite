namespace StoreSuiteSM.Application.DTOs.Reports;

/// <summary>Result of the Cash Flow report for one date range - the rows plus the opening/closing
/// cash balance so the view can render them like a standard cash book.</summary>
public class CashFlowReportDto
{
    /// <summary>Net cash position from every transaction before FromDate.</summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>OpeningBalance plus every non-memo Items row's CashIn minus CashOut.</summary>
    public decimal ClosingBalance { get; set; }

    public List<CashFlowReportItemDto> Items { get; set; } = new();
}
