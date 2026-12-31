using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ProductTypeService : IProductTypeService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductTypeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ProductTypeDto>> GetAllAsync()
    {
        var types = await _unitOfWork.ProductTypes.GetAllWithAttributesAsync();
        var dtos = new List<ProductTypeDto>();
        foreach (var type in types)
        {
            dtos.Add(await ToDtoWithCountsAsync(type));
        }

        return dtos;
    }

    public async Task<ProductTypeDto?> GetByIdAsync(int id)
    {
        var type = await _unitOfWork.ProductTypes.GetByIdWithAttributesAsync(id);
        return type is null ? null : await ToDtoWithCountsAsync(type);
    }

    public async Task<ServiceResult<ProductTypeDto>> CreateAsync(ProductTypeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return ServiceResult<ProductTypeDto>.Failure("Name is required.");
        }

        if ((await _unitOfWork.ProductTypes.FindAsync(t => t.Name == dto.Name)).Count > 0)
        {
            return ServiceResult<ProductTypeDto>.Failure($"A product type named '{dto.Name}' already exists.");
        }

        var validationError = ValidateAttributes(dto.Attributes);
        if (validationError is not null)
        {
            return ServiceResult<ProductTypeDto>.Failure(validationError);
        }

        var type = new ProductType
        {
            Name = dto.Name,
            Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "Piece" : dto.Unit.Trim(),
            TracksStock = dto.TracksStock,
            AllowsDecimalQuantity = dto.AllowsDecimalQuantity,
            IsActive = dto.IsActive
        };

        for (var i = 0; i < dto.Attributes.Count; i++)
        {
            var attribute = dto.Attributes[i];
            type.Attributes.Add(new ProductTypeAttribute
            {
                Name = attribute.Name,
                DataType = attribute.DataType,
                IsRequired = attribute.IsRequired,
                IsVariant = attribute.IsVariant,
                DisplayOrder = i,
                DefaultValue = attribute.DefaultValue
            });
        }

        await _unitOfWork.ProductTypes.AddAsync(type);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<ProductTypeDto>.Success(type.ToDto());
    }

    public async Task<ServiceResult<ProductTypeDto>> UpdateAsync(ProductTypeDto dto)
    {
        var type = await _unitOfWork.ProductTypes.GetByIdWithAttributesAsync(dto.Id);
        if (type is null)
        {
            return ServiceResult<ProductTypeDto>.Failure("Product type not found.");
        }

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return ServiceResult<ProductTypeDto>.Failure("Name is required.");
        }

        if ((await _unitOfWork.ProductTypes.FindAsync(t => t.Name == dto.Name && t.Id != dto.Id)).Count > 0)
        {
            return ServiceResult<ProductTypeDto>.Failure($"A product type named '{dto.Name}' already exists.");
        }

        var validationError = ValidateAttributes(dto.Attributes);
        if (validationError is not null)
        {
            return ServiceResult<ProductTypeDto>.Failure(validationError);
        }

        type.Name = dto.Name;
        type.Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "Piece" : dto.Unit.Trim();
        type.TracksStock = dto.TracksStock;
        type.AllowsDecimalQuantity = dto.AllowsDecimalQuantity;
        type.IsActive = dto.IsActive;
        type.UpdatedAt = DateTime.UtcNow;

        // Preserve the Id of existing attributes (rather than clear-and-rebuild) so that
        // ProductItemAttributeValue rows already pointing at them stay valid.
        foreach (var existing in type.Attributes.ToList())
        {
            if (dto.Attributes.All(a => a.Id != existing.Id))
            {
                type.Attributes.Remove(existing);
            }
        }

        for (var i = 0; i < dto.Attributes.Count; i++)
        {
            var attribute = dto.Attributes[i];
            var existing = type.Attributes.FirstOrDefault(a => a.Id == attribute.Id && attribute.Id != 0);
            if (existing is not null)
            {
                existing.Name = attribute.Name;
                existing.DataType = attribute.DataType;
                existing.IsRequired = attribute.IsRequired;
                existing.IsVariant = attribute.IsVariant;
                existing.DisplayOrder = i;
                existing.DefaultValue = attribute.DefaultValue;
            }
            else
            {
                type.Attributes.Add(new ProductTypeAttribute
                {
                    Name = attribute.Name,
                    DataType = attribute.DataType,
                    IsRequired = attribute.IsRequired,
                    IsVariant = attribute.IsVariant,
                    DisplayOrder = i,
                    DefaultValue = attribute.DefaultValue
                });
            }
        }

        _unitOfWork.ProductTypes.Update(type);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<ProductTypeDto>.Success(type.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var type = await _unitOfWork.ProductTypes.GetByIdAsync(id);
        if (type is null)
        {
            return ServiceResult.Failure("Product type not found.");
        }

        if (await _unitOfWork.ProductTypes.IsInUseAsync(id))
        {
            return ServiceResult.Failure("Cannot delete a product type that still has categories or products using it.");
        }

        _unitOfWork.ProductTypes.Remove(type);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private static string? ValidateAttributes(List<ProductTypeAttributeDto> attributes)
    {
        if (attributes.Any(a => string.IsNullOrWhiteSpace(a.Name)))
        {
            return "Every attribute needs a name.";
        }

        if (attributes.Select(a => a.Name.Trim().ToLowerInvariant()).Distinct().Count() != attributes.Count)
        {
            return "Attribute names must be unique within a product type.";
        }

        foreach (var attribute in attributes)
        {
            if (attribute.DataType == ProductAttributeDataType.Number
                && !string.IsNullOrWhiteSpace(attribute.DefaultValue)
                && !decimal.TryParse(attribute.DefaultValue, out _))
            {
                return $"'{attribute.Name}' — default value must be a number.";
            }

            if (attribute.DataType == ProductAttributeDataType.Dropdown
                && string.IsNullOrWhiteSpace(attribute.DefaultValue))
            {
                return $"'{attribute.Name}' — enter at least one dropdown option (comma-separated).";
            }
        }

        return null;
    }

    private async Task<ProductTypeDto> ToDtoWithCountsAsync(ProductType type)
    {
        var dto = type.ToDto();
        dto.CategoryCount = (await _unitOfWork.Categories.FindAsync(c => c.ProductTypeId == type.Id)).Count;
        dto.ProductItemCount = (await _unitOfWork.ProductItems.FindAsync(p => p.ProductTypeId == type.Id)).Count;
        return dto;
    }
}
