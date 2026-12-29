namespace StoreSuiteSM.Application.DTOs.Reports;

public class PartnerProfitShareDto
{
    public string PartnerName { get; set; } = string.Empty;
    public decimal? SharePercentage { get; set; }
    public decimal Amount { get; set; }

    /// <summary>This partner's share of gross revenue (item LineTotal, before cost) across the same
    /// sales - net of returns, but NOT adjusted for delivery charge/expenses the way Amount
    /// (profit) is, since those aren't tied to revenue.</summary>
    public decimal RevenueAmount { get; set; }
}
