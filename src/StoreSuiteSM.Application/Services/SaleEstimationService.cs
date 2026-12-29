using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class SaleEstimationService : ISaleEstimationService
{
    private readonly IUnitOfWork _unitOfWork;

    public SaleEstimationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<SaleEstimationDto>> GetPagedAsync(string? search, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.SaleEstimations.GetPagedWithItemsAsync(search, page, pageSize);
        return new PagedResult<SaleEstimationDto>
        {
            Items = items.Select(s => s.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<SaleEstimationDto?> GetByIdAsync(int id)
    {
        var estimation = await _unitOfWork.SaleEstimations.GetByIdWithItemsAsync(id);
        return estimation?.ToDto();
    }

    public async Task<ServiceResult<SaleEstimationDto>> CreateAsync(SaleEstimationDto dto)
    {
        var validationError = await ValidateAsync(dto);
        if (validationError is not null)
        {
            return ServiceResult<SaleEstimationDto>.Failure(validationError);
        }

        var estimation = new SaleEstimation
        {
            EstimateNumber = dto.EstimateNumber,
            CustomerName = dto.CustomerName,
            EstimateDate = dto.EstimateDate,
            DeliveryCharge = dto.DeliveryCharge,
            Items = dto.Items.Select(i => new SaleEstimationItem
            {
                ProductBatchId = i.ProductBatchId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Discount = i.Discount
            }).ToList()
        };

        await _unitOfWork.SaleEstimations.AddAsync(estimation);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.SaleEstimations.GetByIdWithItemsAsync(estimation.Id);
        return ServiceResult<SaleEstimationDto>.Success(created!.ToDto());
    }

    public async Task<ServiceResult<SaleEstimationDto>> UpdateAsync(SaleEstimationDto dto)
    {
        var estimation = await _unitOfWork.SaleEstimations.GetByIdWithItemsAsync(dto.Id);
        if (estimation is null)
        {
            return ServiceResult<SaleEstimationDto>.Failure("Estimate not found.");
        }

        if (estimation.Status == EstimationStatus.Converted)
        {
            return ServiceResult<SaleEstimationDto>.Failure("This estimate has already been converted to a sale and can no longer be edited.");
        }

        var validationError = await ValidateAsync(dto);
        if (validationError is not null)
        {
            return ServiceResult<SaleEstimationDto>.Failure(validationError);
        }

        estimation.CustomerName = dto.CustomerName;
        estimation.EstimateDate = dto.EstimateDate;
        estimation.DeliveryCharge = dto.DeliveryCharge;
        estimation.UpdatedAt = DateTime.UtcNow;

        // Estimation items carry no downstream references of their own (unlike a real SaleItem,
        // which decrements stock) - a full clear-and-rebuild is simpler than diffing and just as
        // safe here, same approach already used for ProductCombo.Items.
        estimation.Items.Clear();
        foreach (var item in dto.Items)
        {
            estimation.Items.Add(new SaleEstimationItem
            {
                ProductBatchId = item.ProductBatchId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Discount = item.Discount
            });
        }

        _unitOfWork.SaleEstimations.Update(estimation);
        await _unitOfWork.SaveChangesAsync();

        var saved = await _unitOfWork.SaleEstimations.GetByIdWithItemsAsync(estimation.Id);
        return ServiceResult<SaleEstimationDto>.Success(saved!.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var estimation = await _unitOfWork.SaleEstimations.GetByIdAsync(id);
        if (estimation is null)
        {
            return ServiceResult.Failure("Estimate not found.");
        }

        if (estimation.Status == EstimationStatus.Converted)
        {
            return ServiceResult.Failure("This estimate has already been converted to a sale and can no longer be deleted.");
        }

        _unitOfWork.SaleEstimations.Remove(estimation);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MarkConvertedAsync(int estimationId, int saleId)
    {
        var estimation = await _unitOfWork.SaleEstimations.GetByIdAsync(estimationId);
        if (estimation is null)
        {
            return ServiceResult.Failure("Estimate not found.");
        }

        estimation.Status = EstimationStatus.Converted;
        estimation.ConvertedSaleId = saleId;
        estimation.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.SaleEstimations.Update(estimation);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private async Task<string?> ValidateAsync(SaleEstimationDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.EstimateNumber))
        {
            return "Estimate number is required.";
        }

        if (string.IsNullOrWhiteSpace(dto.CustomerName))
        {
            return "Customer name is required.";
        }

        if (dto.Items.Count == 0)
        {
            return "A sale estimate must have at least one line item.";
        }

        var duplicate = await _unitOfWork.SaleEstimations.FindAsync(s => s.EstimateNumber == dto.EstimateNumber && s.Id != dto.Id);
        if (duplicate.Count > 0)
        {
            return $"Estimate number '{dto.EstimateNumber}' is already in use.";
        }

        if (dto.DeliveryCharge < 0)
        {
            return "Delivery charge cannot be negative.";
        }

        foreach (var lineItem in dto.Items)
        {
            var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(lineItem.ProductBatchId);
            if (batch is null)
            {
                return $"Batch #{lineItem.ProductBatchId} does not exist.";
            }

            if (lineItem.Discount < 0 || lineItem.Discount > lineItem.Quantity * lineItem.UnitPrice)
            {
                return $"Discount for '{batch.ProductItem.Name}' must be between 0 and the line amount.";
            }
        }

        return null;
    }
}
