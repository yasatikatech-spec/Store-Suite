namespace StoreSuiteSM.Application.DTOs.Reports;

/// <summary>One row of the Payment Report - either a customer payment (from a Sale) or a supplier
/// payment (from a Purchase Order). Same shape for both so the report can switch between them with
/// one filter instead of two differently-structured tables.</summary>
public class PaymentReportItemDto
{
    /// <summary>"Customer" or "Supplier".</summary>
    public string PartyType { get; set; } = string.Empty;

    public int ReferenceId { get; set; }

    /// <summary>Invoice number (customer) or order number (supplier).</summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    /// <summary>Customer name or supplier name.</summary>
    public string PartyName { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    /// <summary>Sum of Expense rows linked to this sale (e.g. delivery/packaging) - always 0 on the
    /// Supplier side, since Expense only links to Sale, not PurchaseOrder.</summary>
    public decimal ExpenseAmount { get; set; }

    /// <summary>TotalAmount minus BalanceAmount - how much has actually been collected/paid so far.</summary>
    public decimal PaymentReceived { get; set; }

    public string PaymentStatus { get; set; } = string.Empty;

    /// <summary>Outstanding amount still owed (Credit).</summary>
    public decimal? BalanceAmount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime? FollowUpDate { get; set; }
}
