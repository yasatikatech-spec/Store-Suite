using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ProductComboService : IProductComboService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductComboService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ProductComboDto>> GetAllOrderedAsync()
    {
        var combos = await _unitOfWork.ProductCombos.GetAllOrderedAsync();
        return combos.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<ProductComboDto>> GetActiveOrderedAsync()
    {
        var combos = await _unitOfWork.ProductCombos.GetActiveOrderedAsync();
        return combos.Select(c => c.ToDto()).ToList();
    }

    public async Task<ProductComboDto?> GetByIdAsync(int id)
    {
        var combo = await _unitOfWork.ProductCombos.GetByIdWithItemsAsync(id);
        return combo?.ToDto();
    }

    public async Task<ServiceResult<ProductComboDto>> CreateAsync(ProductComboDto dto)
    {
        var validationError = await ValidateAsync(dto);
        if (validationError is not null)
        {
            return ServiceResult<ProductComboDto>.Failure(validationError);
        }

        var combo = new ProductCombo
        {
            Name = dto.Name.Trim(),
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            ComboPrice = dto.ComboPrice,
            IsActive = dto.IsActive,
            DisplayOrder = dto.DisplayOrder,
            Items = dto.Items.Select(i => new ProductComboItem
            {
                ProductItemId = i.ProductItemId,
                Quantity = i.Quantity,
                Alternatives = i.Alternatives.Select(a => new ProductComboItemAlternative
                {
                    ProductItemId = a.ProductItemId,
                    PriceAdjustment = a.PriceAdjustment
                }).ToList()
            }).ToList()
        };

        await _unitOfWork.ProductCombos.AddAsync(combo);
        await _unitOfWork.SaveChangesAsync();

        var saved = await _unitOfWork.ProductCombos.GetByIdWithItemsAsync(combo.Id);
        return ServiceResult<ProductComboDto>.Success(saved!.ToDto());
    }

    public async Task<ServiceResult<ProductComboDto>> UpdateAsync(ProductComboDto dto)
    {
        var combo = await _unitOfWork.ProductCombos.GetByIdWithItemsAsync(dto.Id);
        if (combo is null)
        {
            return ServiceResult<ProductComboDto>.Failure("Combo not found.");
        }

        var validationError = await ValidateAsync(dto);
        if (validationError is not null)
        {
            return ServiceResult<ProductComboDto>.Failure(validationError);
        }

        combo.Name = dto.Name.Trim();
        combo.Description = dto.Description;
        combo.ImageUrl = dto.ImageUrl;
        combo.ComboPrice = dto.ComboPrice;
        combo.IsActive = dto.IsActive;
        combo.DisplayOrder = dto.DisplayOrder;
        combo.UpdatedAt = DateTime.UtcNow;

        // Combo membership carries no downstream references of its own (unlike, say,
        // ProductTypeAttribute rows, which ProductItemAttributeValue points at by Id) - a full
        // clear-and-rebuild is simpler than diffing and just as safe here.
        combo.Items.Clear();
        foreach (var item in dto.Items)
        {
            combo.Items.Add(new ProductComboItem
            {
                ProductItemId = item.ProductItemId,
                Quantity = item.Quantity,
                Alternatives = item.Alternatives.Select(a => new ProductComboItemAlternative
                {
                    ProductItemId = a.ProductItemId,
                    PriceAdjustment = a.PriceAdjustment
                }).ToList()
            });
        }

        _unitOfWork.ProductCombos.Update(combo);
        await _unitOfWork.SaveChangesAsync();

        var saved = await _unitOfWork.ProductCombos.GetByIdWithItemsAsync(combo.Id);
        return ServiceResult<ProductComboDto>.Success(saved!.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var combo = await _unitOfWork.ProductCombos.GetByIdAsync(id);
        if (combo is null)
        {
            return ServiceResult.Failure("Combo not found.");
        }

        _unitOfWork.ProductCombos.Remove(combo);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private async Task<string?> ValidateAsync(ProductComboDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return "Name is required.";
        }

        if (dto.ComboPrice <= 0)
        {
            return "Combo price must be greater than 0.";
        }

        if (dto.Items.Count == 0)
        {
            return "Select at least one product for this combo.";
        }

        foreach (var item in dto.Items)
        {
            if (item.Quantity <= 0)
            {
                return "Each product's quantity must be at least 1.";
            }

            if (await _unitOfWork.ProductItems.GetByIdAsync(item.ProductItemId) is null)
            {
                return "One of the selected products no longer exists.";
            }

            var seenAlternativeProductIds = new HashSet<int>();
            foreach (var alternative in item.Alternatives)
            {
                if (alternative.ProductItemId == item.ProductItemId)
                {
                    return "An alternative can't be the same product as the slot it's swapping.";
                }

                if (!seenAlternativeProductIds.Add(alternative.ProductItemId))
                {
                    return "The same alternative product was added twice for one product.";
                }

                if (await _unitOfWork.ProductItems.GetByIdAsync(alternative.ProductItemId) is null)
                {
                    return "One of the selected alternative products no longer exists.";
                }

                if (dto.ComboPrice + alternative.PriceAdjustment <= 0)
                {
                    return "An alternative's price adjustment can't bring the combo price to zero or below.";
                }
            }
        }

        return null;
    }
}
