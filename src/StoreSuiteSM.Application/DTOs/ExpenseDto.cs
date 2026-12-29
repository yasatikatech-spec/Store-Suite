using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class ExpenseDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }
    public int? PaidByPartnerId { get; set; }
    public string? PaidByPartnerName { get; set; }
    public int? SaleId { get; set; }
    public string? SaleInvoiceNumber { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
}

public class CreateExpenseDto
{
    public int CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public int? PaidByPartnerId { get; set; }
    public int? SaleId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
}

public class UpdateExpenseDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }
    public int? PaidByPartnerId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
}

public class CategoryTotalDto
{
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class ExpenseSummaryDto
{
    public decimal TotalAmount { get; set; }
    public int Count { get; set; }
    public List<CategoryTotalDto> ByCategory { get; set; } = new();
    public List<MonthlyPointDto> MonthlyTrend { get; set; } = new();
}

public class ExpenseCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class CreateExpenseCategoryDto
{
    public string Name { get; set; } = string.Empty;
}
