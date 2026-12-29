namespace StoreSuiteSM.Application.DTOs.Reports;

public class PartnerWithdrawalReportItemDto
{
    public int WithdrawalId { get; set; }
    public DateTime WithdrawalDate { get; set; }
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Note { get; set; }
}
