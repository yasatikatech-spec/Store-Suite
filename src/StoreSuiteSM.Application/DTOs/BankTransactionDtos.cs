using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class BankTransactionDto
{
    public int Id { get; set; }
    public BankTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public string? Reference { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BankTransactionSummaryDto
{
    public decimal AvailableBalance { get; set; }
    public decimal TotalIn { get; set; }
    public decimal TotalOut { get; set; }
    public int TotalCount { get; set; }
    public List<BankTransactionDto> Transactions { get; set; } = new();
}

public class CreateBankTransactionDto
{
    public BankTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string? Reference { get; set; }
}

public class UpdateBankTransactionDto
{
    public int Id { get; set; }
    public BankTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public string? Reference { get; set; }
}
