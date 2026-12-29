using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ExpenseCategoryService : IExpenseCategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public ExpenseCategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ExpenseCategoryDto>> GetAllAsync()
    {
        var categories = await _unitOfWork.ExpenseCategories.GetAllAsync();
        return categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(ToDto)
            .ToList();
    }

    public async Task<ServiceResult<ExpenseCategoryDto>> GetOrCreateAsync(CreateExpenseCategoryDto dto)
    {
        var name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<ExpenseCategoryDto>.Failure("Category name is required.");
        }

        var allCategories = await _unitOfWork.ExpenseCategories.GetAllAsync();
        var existing = allCategories.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return ServiceResult<ExpenseCategoryDto>.Success(ToDto(existing));
        }

        var category = new ExpenseCategory { Name = name };
        await _unitOfWork.ExpenseCategories.AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<ExpenseCategoryDto>.Success(ToDto(category));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _unitOfWork.ExpenseCategories.GetByIdAsync(id);
        if (category is null)
        {
            return ServiceResult.Failure("Category not found.");
        }

        if (await _unitOfWork.ExpenseCategories.HasExpensesAsync(id))
        {
            return ServiceResult.Failure("Cannot delete a category that still has expenses recorded against it.");
        }

        _unitOfWork.ExpenseCategories.Remove(category);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private static ExpenseCategoryDto ToDto(ExpenseCategory category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        IsActive = category.IsActive
    };
}
