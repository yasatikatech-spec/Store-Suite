using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.Categories.GetAllWithProductTypeAsync(cancellationToken);
        return categories.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<CategoryDto>> GetTopLevelAsync()
    {
        var categories = await _unitOfWork.Categories.GetAllWithProductTypeAsync();
        return categories.Where(c => c.ParentCategoryId is null).Select(c => c.ToDto()).ToList();
    }

    public async Task<PagedResult<CategoryDto>> GetPagedAsync(string? search, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.Categories.GetPagedWithProductTypeAsync(search, page, pageSize);
        return new PagedResult<CategoryDto>
        {
            Items = items.Select(c => c.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.Categories.GetByIdWithProductTypeAsync(id);
        return category?.ToDto();
    }

    public async Task<ServiceResult<CategoryDto>> CreateAsync(CategoryDto dto)
    {
        if ((await _unitOfWork.Categories.FindAsync(c => c.Name == dto.Name)).Count > 0)
        {
            return ServiceResult<CategoryDto>.Failure($"A category named '{dto.Name}' already exists.");
        }

        var productType = await _unitOfWork.ProductTypes.GetByIdAsync(dto.ProductTypeId);
        if (productType is null)
        {
            return ServiceResult<CategoryDto>.Failure("Selected product type does not exist.");
        }

        var parentValidation = await ValidateParentCategoryAsync(dto.ParentCategoryId, dto.ProductTypeId, currentCategoryId: null);
        if (parentValidation is not null)
        {
            return ServiceResult<CategoryDto>.Failure(parentValidation);
        }

        var category = new Category
        {
            Name = dto.Name,
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            IsActive = dto.IsActive,
            ProductTypeId = dto.ProductTypeId,
            ParentCategoryId = dto.ParentCategoryId
        };

        await _unitOfWork.Categories.AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        category.ProductType = productType;
        return ServiceResult<CategoryDto>.Success(category.ToDto());
    }

    public async Task<ServiceResult<CategoryDto>> UpdateAsync(CategoryDto dto)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(dto.Id);
        if (category is null)
        {
            return ServiceResult<CategoryDto>.Failure("Category not found.");
        }

        if ((await _unitOfWork.Categories.FindAsync(c => c.Name == dto.Name && c.Id != dto.Id)).Count > 0)
        {
            return ServiceResult<CategoryDto>.Failure($"A category named '{dto.Name}' already exists.");
        }

        var productType = await _unitOfWork.ProductTypes.GetByIdAsync(dto.ProductTypeId);
        if (productType is null)
        {
            return ServiceResult<CategoryDto>.Failure("Selected product type does not exist.");
        }

        var parentValidation = await ValidateParentCategoryAsync(dto.ParentCategoryId, dto.ProductTypeId, currentCategoryId: dto.Id);
        if (parentValidation is not null)
        {
            return ServiceResult<CategoryDto>.Failure(parentValidation);
        }

        category.Name = dto.Name;
        category.Description = dto.Description;
        category.ImageUrl = dto.ImageUrl;
        category.IsActive = dto.IsActive;
        category.ProductTypeId = dto.ProductTypeId;
        category.ParentCategoryId = dto.ParentCategoryId;
        category.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Categories.Update(category);
        await _unitOfWork.SaveChangesAsync();

        category.ProductType = productType;
        return ServiceResult<CategoryDto>.Success(category.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id);
        if (category is null)
        {
            return ServiceResult.Failure("Category not found.");
        }

        if (await _unitOfWork.Categories.HasActiveProductsAsync(id))
        {
            return ServiceResult.Failure("Cannot delete a category that still has active products.");
        }

        if ((await _unitOfWork.Categories.FindAsync(c => c.ParentCategoryId == id)).Count > 0)
        {
            return ServiceResult.Failure("Cannot delete a category that still has subcategories. Delete or reassign them first.");
        }

        _unitOfWork.Categories.Remove(category);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    /// <summary>Enforces a single level of nesting: a subcategory's parent must itself be a
    /// top-level category, a category can't be its own parent, a category that already has
    /// subcategories can't be turned into one, and a subcategory must share its parent's product
    /// type (otherwise it would silently vanish from every product type's category dropdown).
    /// Returns an error message, or null if valid.</summary>
    private async Task<string?> ValidateParentCategoryAsync(int? parentCategoryId, int productTypeId, int? currentCategoryId)
    {
        if (parentCategoryId is null)
        {
            return null;
        }

        if (parentCategoryId == currentCategoryId)
        {
            return "A category cannot be its own parent.";
        }

        var parent = await _unitOfWork.Categories.GetByIdAsync(parentCategoryId.Value);
        if (parent is null)
        {
            return "Selected parent category does not exist.";
        }

        if (parent.ParentCategoryId is not null)
        {
            return "Subcategories can only be one level deep — choose a top-level category as the parent.";
        }

        if (parent.ProductTypeId != productTypeId)
        {
            return "A subcategory must have the same product type as its parent category.";
        }

        if (currentCategoryId is not null &&
            (await _unitOfWork.Categories.FindAsync(c => c.ParentCategoryId == currentCategoryId)).Count > 0)
        {
            return "This category already has subcategories of its own, so it can't also become a subcategory.";
        }

        return null;
    }
}
