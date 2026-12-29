using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class BankTransaction : BaseEntity
{
    public BankTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string? Reference { get; set; }
}
