using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ExpenseService : IExpenseService
{
    private readonly IUnitOfWork _unitOfWork;

    public ExpenseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ExpenseDto>> GetAllAsync()
    {
        var expenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync();
        return expenses.Select(ToDto).ToList();
    }

    public async Task<ExpenseDto?> GetByIdAsync(int id)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        return expense is null ? null : ToDto(expense);
    }

    public async Task<ExpenseSummaryDto> GetSummaryAsync(DateTime fromDate, DateTime toDate)
    {
        var expenses = await _unitOfWork.Expenses.GetByDateRangeAsync(fromDate, toDate);

        return new ExpenseSummaryDto
        {
            TotalAmount = expenses.Sum(e => e.Amount),
            Count = expenses.Count,
            ByCategory = expenses
                .GroupBy(e => e.Category.Name)
                .Select(g => new CategoryTotalDto { Category = g.Key, Amount = g.Sum(e => e.Amount) })
                .OrderByDescending(c => c.Amount)
                .ToList(),
            MonthlyTrend = expenses
                .GroupBy(e => new DateTime(e.ExpenseDate.Year, e.ExpenseDate.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g => new MonthlyPointDto { Label = g.Key.ToString("MMM yyyy"), Value = g.Sum(e => e.Amount) })
                .ToList()
        };
    }

    public async Task<ServiceResult<ExpenseDto>> CreateAsync(CreateExpenseDto dto)
    {
        if (dto.Amount <= 0)
        {
            return ServiceResult<ExpenseDto>.Failure("Amount must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return ServiceResult<ExpenseDto>.Failure("Description is required.");
        }

        if (dto.PaidByPartnerId.HasValue && await _unitOfWork.Partners.GetByIdAsync(dto.PaidByPartnerId.Value) is null)
        {
            return ServiceResult<ExpenseDto>.Failure("Selected partner does not exist.");
        }

        Domain.Entities.Sale? sale = null;
        if (dto.SaleId.HasValue)
        {
            sale = await _unitOfWork.Sales.GetByIdAsync(dto.SaleId.Value);
            if (sale is null)
            {
                return ServiceResult<ExpenseDto>.Failure("Selected sale does not exist.");
            }
        }

        var category = await _unitOfWork.ExpenseCategories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            return ServiceResult<ExpenseDto>.Failure("Selected category does not exist.");
        }

        var expense = new Expense
        {
            CategoryId = dto.CategoryId,
            Description = dto.Description.Trim(),
            Amount = dto.Amount,
            ExpenseDate = dto.ExpenseDate,
            PaidByPartnerId = dto.PaidByPartnerId,
            // Expenses paid from the Yasatika Cash Wallet (no personal partner) are
            // automatically settled with no partner-to-partner debt created.
            IsSettled = !dto.PaidByPartnerId.HasValue,
            SaleId = dto.SaleId,
            PaymentMethod = dto.PaymentMethod
        };

        await _unitOfWork.Expenses.AddAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        expense.Category = category;
        expense.Sale = sale;
        return ServiceResult<ExpenseDto>.Success(ToDto(expense));
    }

    public async Task<ServiceResult<ExpenseDto>> UpdateAsync(UpdateExpenseDto dto)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(dto.Id);
        if (expense is null)
        {
            return ServiceResult<ExpenseDto>.Failure("Expense not found.");
        }

        if (dto.Amount <= 0)
        {
            return ServiceResult<ExpenseDto>.Failure("Amount must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return ServiceResult<ExpenseDto>.Failure("Description is required.");
        }

        if (dto.PaidByPartnerId.HasValue && await _unitOfWork.Partners.GetByIdAsync(dto.PaidByPartnerId.Value) is null)
        {
            return ServiceResult<ExpenseDto>.Failure("Selected partner does not exist.");
        }

        var category = await _unitOfWork.ExpenseCategories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            return ServiceResult<ExpenseDto>.Failure("Selected category does not exist.");
        }

        var hadPersonalPayer = expense.PaidByPartnerId.HasValue;
        expense.CategoryId = dto.CategoryId;
        expense.Description = dto.Description.Trim();
        expense.Amount = dto.Amount;
        expense.ExpenseDate = dto.ExpenseDate;
        expense.PaidByPartnerId = dto.PaidByPartnerId;
        if (!dto.PaidByPartnerId.HasValue)
        {
            expense.IsSettled = true;
        }
        else if (!hadPersonalPayer)
        {
            expense.IsSettled = false;
        }
        expense.PaymentMethod = dto.PaymentMethod;
        expense.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Expenses.Update(expense);
        await _unitOfWork.SaveChangesAsync();

        expense.Category = category;
        return ServiceResult<ExpenseDto>.Success(ToDto(expense));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        if (expense is null)
        {
            return ServiceResult.Failure("Expense not found.");
        }

        _unitOfWork.Expenses.Remove(expense);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private static ExpenseDto ToDto(Expense expense) => new()
    {
        Id = expense.Id,
        CategoryId = expense.CategoryId,
        CategoryName = expense.Category?.Name ?? string.Empty,
        Description = expense.Description,
        Amount = expense.Amount,
        ExpenseDate = expense.ExpenseDate,
        PaidByPartnerId = expense.PaidByPartnerId,
        PaidByPartnerName = expense.PaidByPartner?.Name,
        SaleId = expense.SaleId,
        SaleInvoiceNumber = expense.Sale?.InvoiceNumber,
        PaymentMethod = expense.PaymentMethod
    };
}
