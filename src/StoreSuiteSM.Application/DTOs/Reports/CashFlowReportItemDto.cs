namespace StoreSuiteSM.Application.DTOs.Reports;

/// <summary>One row of the Cash Flow report - every event that actually moves real money in or out
/// of the business (Sale collections, Purchase payments, Expenses, Partner Investments/Withdrawals),
/// plus Reinvested rows shown for transparency with zero cash effect (profit already earned being
/// redeployed into a purchase instead of withdrawn first - see PurchaseOrderPartner.NewAmount).</summary>
public class CashFlowReportItemDto
{
    public DateTime Date { get; set; }

    /// <summary>"Sale", "Purchase", "Expense", "Partner Investment", "Withdrawal", or "Reinvested".</summary>
    public string Type { get; set; } = string.Empty;

    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>Customer/supplier/partner name, or the expense category for an Expense row.</summary>
    public string PartyName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Money received into the business - Sale collections and Partner Investments.</summary>
    public decimal CashIn { get; set; }

    /// <summary>Money paid out of the business - Purchase payments, Expenses, Withdrawals.</summary>
    public decimal CashOut { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>True for a Reinvested row - shown for visibility but excluded from the running
    /// balance, since no real cash actually moved (see class remarks).</summary>
    public bool IsMemo { get; set; }
}
