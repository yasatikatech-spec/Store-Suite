using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class OnlineOrderService : IOnlineOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICouponService _couponService;

    public OnlineOrderService(IUnitOfWork unitOfWork, ICouponService couponService)
    {
        _unitOfWork = unitOfWork;
        _couponService = couponService;
    }

    public async Task<IReadOnlyList<OnlineOrderDto>> GetAllAsync()
    {
        var orders = await _unitOfWork.OnlineOrders.GetAllWithItemsAsync();
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<OnlineOrderDto?> GetByIdAsync(int id)
    {
        var order = await _unitOfWork.OnlineOrders.GetByIdWithItemsAsync(id);
        return order?.ToDto();
    }

    public async Task<ServiceResult<OnlineOrderDto>> PlaceOrderAsync(PlaceOnlineOrderDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.CustomerPhone) || string.IsNullOrWhiteSpace(dto.CustomerAddress))
        {
            return ServiceResult<OnlineOrderDto>.Failure("Name, phone, and address are all required.");
        }

        var order = new OnlineOrder
        {
            CustomerName = dto.CustomerName.Trim(),
            CustomerPhone = dto.CustomerPhone.Trim(),
            CustomerAddress = dto.CustomerAddress.Trim(),
            IsGiftWrap = dto.IsGiftWrap,
            GiftMessage = string.IsNullOrWhiteSpace(dto.GiftMessage) ? null : dto.GiftMessage.Trim()
        };

        // A combo's items/price are never taken from the client - only the combo's own Id is
        // trusted, and everything else is rebuilt here from the combo's current definition, the
        // same invariant already applied to single-product Buy Now below.
        if (dto.ComboId.HasValue)
        {
            var combo = await _unitOfWork.ProductCombos.GetByIdWithItemsAsync(dto.ComboId.Value);
            if (combo is null || !combo.IsActive)
            {
                return ServiceResult<OnlineOrderDto>.Failure("This combo is no longer available.");
            }

            var comboQuantity = Math.Max(1, dto.ComboQuantity);

            // Combo items get new identity Ids every time an admin edits the combo (clear-and-
            // rebuild), so a selection referencing a slot that no longer exists is a real, reachable
            // case (not just a tampered request) - fail loud rather than silently keeping the default.
            if (dto.ComboSelections is not null)
            {
                var validItemIds = combo.Items.Select(i => i.Id).ToHashSet();
                if (dto.ComboSelections.Keys.Any(id => !validItemIds.Contains(id)))
                {
                    return ServiceResult<OnlineOrderDto>.Failure("This combo has changed — please review your selections again.");
                }
            }

            decimal priceAdjustmentTotal = 0;

            foreach (var comboItem in combo.Items)
            {
                var selectedProductId = comboItem.ProductItemId;
                if (dto.ComboSelections is not null && dto.ComboSelections.TryGetValue(comboItem.Id, out var chosenProductId) && chosenProductId != comboItem.ProductItemId)
                {
                    var alternative = comboItem.Alternatives.FirstOrDefault(a => a.ProductItemId == chosenProductId);
                    if (alternative is null)
                    {
                        return ServiceResult<OnlineOrderDto>.Failure("One of your selected swaps is no longer available for this combo.");
                    }

                    selectedProductId = chosenProductId;
                    priceAdjustmentTotal += alternative.PriceAdjustment * comboQuantity;
                }

                var product = await _unitOfWork.ProductItems.GetByIdWithCategoryAsync(selectedProductId);
                if (product is null || !product.IsPublishedOnline || !product.IsActive || !product.StorefrontPrice.HasValue || product.IsMarkedOutOfStock)
                {
                    return ServiceResult<OnlineOrderDto>.Failure($"'{combo.Name}' is no longer available — one of its products was removed from the store.");
                }

                var requiredQuantity = comboItem.Quantity * comboQuantity;
                var available = product.Batches.Sum(b => b.QuantityRemaining);
                if (requiredQuantity > available)
                {
                    return ServiceResult<OnlineOrderDto>.Failure($"Only {available} of '{product.Name}' left in stock for this combo.");
                }

                order.Items.Add(new OnlineOrderItem
                {
                    ProductItemId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.StorefrontPrice.Value,
                    Quantity = requiredQuantity
                });
            }

            order.ProductComboId = combo.Id;
            order.ComboName = combo.Name;
            order.ComboPrice = combo.ComboPrice * comboQuantity + priceAdjustmentTotal;
        }
        else
        {
            if (dto.Items.Count == 0)
            {
                return ServiceResult<OnlineOrderDto>.Failure("Your cart is empty.");
            }

            foreach (var line in dto.Items)
            {
                if (line.Quantity <= 0)
                {
                    continue;
                }

                var product = await _unitOfWork.ProductItems.GetByIdWithCategoryAsync(line.ProductItemId);
                if (product is null || !product.IsPublishedOnline || !product.IsActive || !product.StorefrontPrice.HasValue || product.IsMarkedOutOfStock)
                {
                    return ServiceResult<OnlineOrderDto>.Failure($"A product in your cart is no longer available.");
                }

                var available = product.Batches.Sum(b => b.QuantityRemaining);
                if (line.Quantity > available)
                {
                    return ServiceResult<OnlineOrderDto>.Failure($"Only {available} of '{product.Name}' left in stock.");
                }

                order.Items.Add(new OnlineOrderItem
                {
                    ProductItemId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.StorefrontPrice.Value,
                    Quantity = line.Quantity
                });
            }
        }

        if (order.Items.Count == 0)
        {
            return ServiceResult<OnlineOrderDto>.Failure("Your cart is empty.");
        }

        if (!string.IsNullOrWhiteSpace(dto.CouponCode))
        {
            var subtotal = order.ComboPrice ?? order.Items.Sum(i => i.LineTotal);
            var couponResult = await _couponService.ValidateAsync(dto.CouponCode, subtotal);
            if (!couponResult.Succeeded)
            {
                return ServiceResult<OnlineOrderDto>.Failure(couponResult.Error!);
            }

            order.CouponCode = couponResult.Data!.Code;
            order.DiscountAmount = couponResult.Data.DiscountAmount;

            // Usage increment shares this same SaveChanges call with the order add below, so both
            // commit together - a coupon is never marked used for an order that didn't actually save.
            var coupon = await _unitOfWork.Coupons.GetByIdAsync(couponResult.Data.CouponId);
            coupon!.UsageCount++;
            _unitOfWork.Coupons.Update(coupon);
        }

        await _unitOfWork.OnlineOrders.AddAsync(order);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.OnlineOrders.GetByIdWithItemsAsync(order.Id);
        return ServiceResult<OnlineOrderDto>.Success(created!.ToDto());
    }

    public async Task<ServiceResult<OnlineOrderDto>> UpdateStatusAsync(int id, OnlineOrderStatus status)
    {
        var order = await _unitOfWork.OnlineOrders.GetByIdWithItemsAsync(id);
        if (order is null)
        {
            return ServiceResult<OnlineOrderDto>.Failure("Order not found.");
        }

        order.Status = status;
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult<OnlineOrderDto>.Success(order.ToDto());
    }
}
