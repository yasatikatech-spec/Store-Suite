using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _unitOfWork;

    public CouponService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CouponDto>> GetAllOrderedAsync()
    {
        var coupons = await _unitOfWork.Coupons.GetAllOrderedAsync();
        return coupons.Select(c => c.ToDto()).ToList();
    }

    public async Task<CouponDto?> GetByIdAsync(int id)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
        return coupon?.ToDto();
    }

    public async Task<ServiceResult<CouponDto>> CreateAsync(CouponDto dto)
    {
        var validationError = await ValidateFieldsAsync(dto, existingId: null);
        if (validationError is not null)
        {
            return ServiceResult<CouponDto>.Failure(validationError);
        }

        var coupon = new Coupon
        {
            Code = dto.Code.Trim().ToUpper(),
            DiscountType = dto.DiscountType,
            DiscountValue = dto.DiscountValue,
            MinOrderAmount = dto.MinOrderAmount,
            ExpiryDate = dto.ExpiryDate,
            MaxUsageCount = dto.MaxUsageCount,
            IsActive = dto.IsActive
        };

        await _unitOfWork.Coupons.AddAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<CouponDto>.Success(coupon.ToDto());
    }

    public async Task<ServiceResult<CouponDto>> UpdateAsync(CouponDto dto)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdAsync(dto.Id);
        if (coupon is null)
        {
            return ServiceResult<CouponDto>.Failure("Coupon not found.");
        }

        var validationError = await ValidateFieldsAsync(dto, existingId: dto.Id);
        if (validationError is not null)
        {
            return ServiceResult<CouponDto>.Failure(validationError);
        }

        coupon.Code = dto.Code.Trim().ToUpper();
        coupon.DiscountType = dto.DiscountType;
        coupon.DiscountValue = dto.DiscountValue;
        coupon.MinOrderAmount = dto.MinOrderAmount;
        coupon.ExpiryDate = dto.ExpiryDate;
        coupon.MaxUsageCount = dto.MaxUsageCount;
        coupon.IsActive = dto.IsActive;
        coupon.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Coupons.Update(coupon);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<CouponDto>.Success(coupon.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
        if (coupon is null)
        {
            return ServiceResult.Failure("Coupon not found.");
        }

        _unitOfWork.Coupons.Remove(coupon);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<CouponValidationDto>> ValidateAsync(string code, decimal orderSubtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return ServiceResult<CouponValidationDto>.Failure("Enter a coupon code.");
        }

        var coupon = await _unitOfWork.Coupons.GetByCodeAsync(code);
        if (coupon is null || !coupon.IsActive)
        {
            return ServiceResult<CouponValidationDto>.Failure("That coupon code isn't valid.");
        }

        if (coupon.ExpiryDate.HasValue && coupon.ExpiryDate.Value.Date < DateTime.UtcNow.Date)
        {
            return ServiceResult<CouponValidationDto>.Failure("That coupon has expired.");
        }

        if (coupon.MaxUsageCount.HasValue && coupon.UsageCount >= coupon.MaxUsageCount.Value)
        {
            return ServiceResult<CouponValidationDto>.Failure("That coupon has reached its usage limit.");
        }

        if (coupon.MinOrderAmount.HasValue && orderSubtotal < coupon.MinOrderAmount.Value)
        {
            return ServiceResult<CouponValidationDto>.Failure($"This coupon needs a minimum order of {coupon.MinOrderAmount.Value:C}.");
        }

        var discount = coupon.DiscountType == CouponDiscountType.Percentage
            ? Math.Round(orderSubtotal * coupon.DiscountValue / 100, 2)
            : coupon.DiscountValue;
        discount = Math.Min(discount, orderSubtotal);

        return ServiceResult<CouponValidationDto>.Success(new CouponValidationDto
        {
            CouponId = coupon.Id,
            Code = coupon.Code,
            DiscountAmount = discount
        });
    }

    private async Task<string?> ValidateFieldsAsync(CouponDto dto, int? existingId)
    {
        var code = dto.Code?.Trim().ToUpper() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code) || code.Length > 30)
        {
            return "Enter a code up to 30 characters.";
        }

        var existing = await _unitOfWork.Coupons.GetByCodeAsync(code);
        if (existing is not null && existing.Id != existingId)
        {
            return $"Code '{code}' is already in use.";
        }

        if (dto.DiscountValue <= 0)
        {
            return "Discount value must be greater than 0.";
        }

        if (dto.DiscountType == CouponDiscountType.Percentage && dto.DiscountValue > 100)
        {
            return "A percentage discount can't exceed 100.";
        }

        if (dto.MinOrderAmount is < 0)
        {
            return "Minimum order amount can't be negative.";
        }

        if (dto.MaxUsageCount is <= 0)
        {
            return "Usage limit must be at least 1.";
        }

        return null;
    }
}
