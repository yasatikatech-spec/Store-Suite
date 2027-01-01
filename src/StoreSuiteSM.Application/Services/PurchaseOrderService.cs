using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPartnerFinanceService _partnerFinanceService;

    public PurchaseOrderService(IUnitOfWork unitOfWork, IPartnerFinanceService partnerFinanceService)
    {
        _unitOfWork = unitOfWork;
        _partnerFinanceService = partnerFinanceService;
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _unitOfWork.PurchaseOrders.GetAllWithItemsAsync(cancellationToken);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(string? search, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.PurchaseOrders.GetPagedWithItemsAsync(search, page, pageSize);
        return new PagedResult<PurchaseOrderDto>
        {
            Items = items.Select(o => o.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(id);
        return order?.ToDto();
    }

    public async Task<ServiceResult<PurchaseOrderDto>> CreateAsync(PurchaseOrderDto dto)
    {
        if (dto.Items.Count == 0)
        {
            return ServiceResult<PurchaseOrderDto>.Failure("A purchase order must have at least one line item.");
        }

        if (string.IsNullOrWhiteSpace(dto.OrderNumber))
        {
            dto.OrderNumber = await GenerateUniqueOrderNumberAsync();
        }
        else
        {
            dto.OrderNumber = dto.OrderNumber.Trim();
            if ((await _unitOfWork.PurchaseOrders.FindAsync(o => o.OrderNumber == dto.OrderNumber)).Count > 0)
            {
                return ServiceResult<PurchaseOrderDto>.Failure($"Order number '{dto.OrderNumber}' is already in use.");
            }
        }

        var totalAmount = dto.Items.Sum(i => i.Quantity * i.UnitCost);
        var shareError = await ValidatePartnerSharesAsync(dto.PartnerShares, totalAmount);
        if (shareError is not null)
        {
            return ServiceResult<PurchaseOrderDto>.Failure(shareError);
        }

        var balanceAmount = dto.PaymentStatus switch
        {
            SupplierPaymentStatus.Paid => 0m,
            SupplierPaymentStatus.Partial => Math.Clamp(dto.BalanceAmount ?? totalAmount, 0m, totalAmount),
            _ => totalAmount
        };

        var order = new PurchaseOrder
        {
            OrderNumber = dto.OrderNumber,
            PurchaseInvoiceNumber = string.IsNullOrWhiteSpace(dto.PurchaseInvoiceNumber) ? null : dto.PurchaseInvoiceNumber.Trim(),
            SupplierName = dto.SupplierName.Trim(),
            OrderDate = dto.OrderDate,
            Status = PurchaseOrderStatus.Draft,
            PaymentStatus = dto.PaymentStatus,
            PaymentMethod = dto.PaymentMethod,
            FollowUpDate = dto.FollowUpDate,
            BalanceAmount = balanceAmount
        };

        foreach (var lineItem in dto.Items)
        {
            var product = await _unitOfWork.ProductItems.GetByIdAsync(lineItem.ProductItemId);
            if (product is null)
            {
                return ServiceResult<PurchaseOrderDto>.Failure($"Product #{lineItem.ProductItemId} does not exist.");
            }

            var poLineNet = lineItem.Quantity * lineItem.UnitCost;
            var poTax = lineItem.GstRate > 0m
                ? Math.Round(poLineNet * lineItem.GstRate / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;
            order.Items.Add(new PurchaseOrderItem
            {
                ProductItemId = lineItem.ProductItemId,
                Quantity = lineItem.Quantity,
                UnitCost = lineItem.UnitCost,
                GstRate = lineItem.GstRate,
                TaxAmount = poTax,
                SellingPrice = lineItem.SellingPrice,
                DeliveryCharge = lineItem.DeliveryCharge,
                OtherCharge = lineItem.OtherCharge
            });
        }

        foreach (var share in dto.PartnerShares)
        {
            order.PartnerShares.Add(new PurchaseOrderPartner
            {
                PartnerId = share.PartnerId,
                SharePercentage = share.SharePercentage,
                NewAmount = share.NewAmount,
                PaymentMethod = share.PaymentMethod
            });
        }

        await _unitOfWork.PurchaseOrders.AddAsync(order);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(order.Id);
        return ServiceResult<PurchaseOrderDto>.Success(created!.ToDto());
    }

    public async Task<ServiceResult<PurchaseOrderDto>> UpdateAsync(PurchaseOrderDto dto)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(dto.Id);
        if (order is null)
        {
            return ServiceResult<PurchaseOrderDto>.Failure("Purchase order not found.");
        }

        if (order.Status == PurchaseOrderStatus.Cancelled)
        {
            return ServiceResult<PurchaseOrderDto>.Failure("Cancelled purchase orders cannot be edited.");
        }

        if (dto.Items.Count == 0 || dto.Items.Any(i => i.Quantity <= 0 || i.UnitCost < 0
            || i.SellingPrice < 0 || i.DeliveryCharge < 0 || i.OtherCharge < 0))
            return ServiceResult<PurchaseOrderDto>.Failure("Add at least one product with a positive quantity and non-negative prices and charges.");

        var existingIds = order.Items.Select(i => i.Id).ToHashSet();
        var submittedIds = dto.Items.Where(i => i.Id != 0).Select(i => i.Id).ToList();
        if (submittedIds.Distinct().Count() != submittedIds.Count || submittedIds.Any(id => !existingIds.Contains(id)))
            return ServiceResult<PurchaseOrderDto>.Failure("The purchase order lines have changed. Reload the order and try again.");

        foreach (var line in dto.Items)
        {
            if (await _unitOfWork.ProductItems.GetByIdAsync(line.ProductItemId) is null)
                return ServiceResult<PurchaseOrderDto>.Failure($"Product #{line.ProductItemId} does not exist.");
        }

        if (order.Status == PurchaseOrderStatus.Received)
        {
            var correctionError = await ValidateReceivedCorrectionAsync(order, dto);
            if (correctionError is not null)
                return ServiceResult<PurchaseOrderDto>.Failure(correctionError);
        }

        if ((await _unitOfWork.PurchaseOrders.FindAsync(o => o.OrderNumber == dto.OrderNumber && o.Id != dto.Id)).Count > 0)
        {
            return ServiceResult<PurchaseOrderDto>.Failure($"Order number '{dto.OrderNumber}' is already in use.");
        }

        var totalAmount = dto.Items.Sum(i => i.Quantity * i.UnitCost);
        var shareError = await ValidatePartnerSharesAsync(dto.PartnerShares, totalAmount, dto.Id);
        if (shareError is not null)
        {
            return ServiceResult<PurchaseOrderDto>.Failure(shareError);
        }

        // Validate everything before changing tracked stock. Save the order and batches together.
        if (order.Status == PurchaseOrderStatus.Received)
        {
            foreach (var line in dto.Items)
            {
                var batch = order.Items.Single(i => i.Id == line.Id).Batch!;
                batch.QuantityRemaining = batch.QuantityRemaining + line.Quantity - batch.QuantityPurchased;
                batch.QuantityPurchased = line.Quantity;
                batch.ProductItemId = line.ProductItemId;
                batch.CostPrice = line.UnitCost;
                batch.DeliveryCharge = line.DeliveryCharge!.Value;
                batch.OtherCharge = line.OtherCharge!.Value;
                batch.UnitPrice = line.SellingPrice!.Value + batch.DeliveryCharge + batch.OtherCharge;
                batch.BatchNumber = dto.OrderNumber;
                batch.UpdatedAt = DateTime.UtcNow;
            }
        }

        order.OrderNumber = dto.OrderNumber;
        order.PurchaseInvoiceNumber = string.IsNullOrWhiteSpace(dto.PurchaseInvoiceNumber) ? null : dto.PurchaseInvoiceNumber.Trim();
        order.SupplierName = dto.SupplierName;
        order.OrderDate = dto.OrderDate;
        order.UpdatedAt = DateTime.UtcNow;

        foreach (var existing in order.Items.ToList())
        {
            if (dto.Items.All(i => i.Id != existing.Id))
            {
                order.Items.Remove(existing);
            }
        }

        foreach (var lineItem in dto.Items)
        {
            var poLineNet = lineItem.Quantity * lineItem.UnitCost;
            var poTax = lineItem.GstRate > 0m
                ? Math.Round(poLineNet * lineItem.GstRate / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;
            var existing = order.Items.FirstOrDefault(i => i.Id == lineItem.Id && lineItem.Id != 0);
            if (existing is not null)
            {
                existing.ProductItemId = lineItem.ProductItemId;
                existing.Quantity = lineItem.Quantity;
                existing.UnitCost = lineItem.UnitCost;
                existing.GstRate = lineItem.GstRate;
                existing.TaxAmount = poTax;
                existing.SellingPrice = lineItem.SellingPrice;
                existing.DeliveryCharge = lineItem.DeliveryCharge;
                existing.OtherCharge = lineItem.OtherCharge;
            }
            else
            {
                order.Items.Add(new PurchaseOrderItem
                {
                    ProductItemId = lineItem.ProductItemId,
                    Quantity = lineItem.Quantity,
                    UnitCost = lineItem.UnitCost,
                    GstRate = lineItem.GstRate,
                    TaxAmount = poTax,
                    SellingPrice = lineItem.SellingPrice,
                    DeliveryCharge = lineItem.DeliveryCharge,
                    OtherCharge = lineItem.OtherCharge
                });
            }
        }

        order.PartnerShares.Clear();
        foreach (var share in dto.PartnerShares)
        {
            order.PartnerShares.Add(new PurchaseOrderPartner
            {
                PartnerId = share.PartnerId,
                SharePercentage = share.SharePercentage,
                NewAmount = share.NewAmount,
                PaymentMethod = share.PaymentMethod
            });
        }

        // GetByIdWithItemsAsync returns tracked entities; avoid marking the entire graph
        // (including historical sales loaded for validation) modified.
        await _unitOfWork.SaveChangesAsync();

        var updated = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(order.Id);
        return ServiceResult<PurchaseOrderDto>.Success(updated!.ToDto());
    }

    private async Task<string?> ValidateReceivedCorrectionAsync(PurchaseOrder order, PurchaseOrderDto dto)
    {
        if (dto.Items.Count != order.Items.Count || dto.Items.Any(i => i.Id == 0))
            return "Received orders must keep their existing lines. Correct each line instead of adding or removing stock batches.";

        if (order.Returns.Count > 0)
            return "This order has supplier returns and cannot be corrected. Use product editing or stock corrections for further changes.";

        var hasSales = order.Items.Any(i => i.Batch?.SaleItems.Count > 0);
        if (hasSales && (dto.PartnerShares.Count != order.PartnerShares.Count
            || dto.PartnerShares.Any(s => !order.PartnerShares.Any(old => old.PartnerId == s.PartnerId
                && old.SharePercentage == s.SharePercentage && old.NewAmount == s.NewAmount && old.PaymentMethod == s.PaymentMethod))))
            return "Partner funding cannot be changed after stock from this order has been sold.";

        foreach (var line in dto.Items)
        {
            var item = order.Items.Single(i => i.Id == line.Id);
            var batch = item.Batch;
            if (batch is null)
                return "A received stock batch is missing. This order cannot be corrected.";
            if (line.SellingPrice is null || line.DeliveryCharge is null || line.OtherCharge is null)
                return "Selling price, delivery charge, and other charge are required for every received line.";

            var remaining = batch.QuantityRemaining + line.Quantity - batch.QuantityPurchased;
            if (remaining < 0)
                return $"The corrected quantity for '{item.ProductItem.Name}' would make its remaining stock invalid.";

            // Reports read batch costs and order funding rather than historical snapshots.
            if (hasSales && (line.Quantity != item.Quantity || line.UnitCost != item.UnitCost
                || line.DeliveryCharge != batch.DeliveryCharge || line.OtherCharge != batch.OtherCharge))
                return "Quantities, costs, and charges cannot be corrected after stock from this order has been sold. Use Stock Corrections for quantity adjustments. Selling prices can still be updated.";

            if (line.ProductItemId != item.ProductItemId)
            {
                if (batch.SaleItems.Count > 0
                    || (await _unitOfWork.StockCorrections.FindAsync(c => c.ProductBatchId == batch.Id)).Count > 0
                    || (await _unitOfWork.SaleEstimations.GetAllWithItemsAsync()).Any(e => e.Items.Any(i => i.ProductBatchId == batch.Id)))
                    return $"The product for '{item.ProductItem.Name}' cannot be replaced because its batch is used by a sale, estimate, or stock correction. Edit the product's details instead.";
            }
        }

        return null;
    }

    /// <summary>Validates every partner share on a purchase order being created/updated. Beyond the
    /// basic New Amount checks, also enforces that whatever's being reinvested (ShareAmount minus
    /// NewAmount) can actually be funded from that partner's current Cash in Hand (Sale Cost
    /// Recovered + Profit) - reinvesting more than they've actually recovered/earned would silently
    /// push their ledger's Sale Cost/Profit sub-columns negative (see PartnerFinanceService).
    ///
    /// existingOrderId is passed on Update so this order's OWN already-committed reinvestment
    /// (already reflected in the partner's current Cash in Hand via prior purchase orders) doesn't
    /// get counted against itself - only a genuine *increase* over what this order already reinvests
    /// needs to fit within currently-available cash.</summary>
    private async Task<string?> ValidatePartnerSharesAsync(List<PurchaseOrderPartnerDto> shares, decimal totalAmount, int? existingOrderId = null)
    {
        if (shares.Count == 0)
        {
            return null;
        }

        if (shares.Select(s => s.PartnerId).Distinct().Count() != shares.Count || shares.Any(s => s.SharePercentage <= 0 || s.SharePercentage > 100))
            return "Use each partner once with a share percentage greater than zero and at most 100%.";

        var total = shares.Sum(s => s.SharePercentage);
        if (Math.Abs(total - 100) > 0.01m)
        {
            return $"Partner shares must add up to 100%. Currently: {total}%.";
        }

        var oldReinvestedByPartner = new Dictionary<int, decimal>();
        if (existingOrderId.HasValue)
        {
            var existingOrder = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(existingOrderId.Value);
            if (existingOrder is not null)
            {
                foreach (var oldShare in existingOrder.PartnerShares)
                {
                    var oldShareAmount = existingOrder.TotalAmount * oldShare.SharePercentage / 100m;
                    oldReinvestedByPartner[oldShare.PartnerId] = Math.Max(0, oldShareAmount - oldShare.NewAmount);
                }
            }
        }

        foreach (var share in shares)
        {
            var partner = await _unitOfWork.Partners.GetByIdAsync(share.PartnerId);
            if (partner is null)
            {
                return $"Partner #{share.PartnerId} does not exist.";
            }

            if (share.NewAmount < 0)
            {
                return $"'{partner.Name}' — New Amount cannot be negative.";
            }

            var shareAmount = totalAmount * share.SharePercentage / 100m;
            if (share.NewAmount > shareAmount + 0.01m)
            {
                return $"'{partner.Name}' — New Amount ({share.NewAmount:0.##}) cannot exceed their Share Amount ({shareAmount:0.##}) for this order.";
            }

            var reinvested = Math.Max(0, shareAmount - share.NewAmount);
            var oldReinvested = oldReinvestedByPartner.GetValueOrDefault(share.PartnerId);
            var marginalIncrease = Math.Max(0, reinvested - oldReinvested);
            if (marginalIncrease > 0.01m)
            {
                var availableCashInHand = await _partnerFinanceService.GetAvailableCashInHandAsync(share.PartnerId);
                if (marginalIncrease > availableCashInHand + 0.01m)
                {
                    return $"'{partner.Name}' — cannot reinvest {reinvested:0.##} from Cash in Hand (an increase of {marginalIncrease:0.##} over what this order already reinvests); only {availableCashInHand:0.##} is currently available. Raise New Amount to fund more of their share with fresh cash instead.";
                }
            }
        }

        return null;
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdAsync(id);
        if (order is null)
        {
            return ServiceResult.Failure("Purchase order not found.");
        }

        if (order.Status == PurchaseOrderStatus.Received)
        {
            return ServiceResult.Failure("Received purchase orders cannot be deleted.");
        }

        _unitOfWork.PurchaseOrders.Remove(order);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ReceiveAsync(int id, IReadOnlyList<ReceivePurchaseOrderLineItemDto> lineItems)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(id);
        if (order is null)
        {
            return ServiceResult.Failure("Purchase order not found.");
        }

        if (order.Status == PurchaseOrderStatus.Received)
        {
            return ServiceResult.Failure("Purchase order has already been received.");
        }

        if (order.Status == PurchaseOrderStatus.Cancelled)
        {
            return ServiceResult.Failure("A cancelled purchase order cannot be received.");
        }

        var lineItemsByPurchaseOrderItemId = lineItems.ToDictionary(l => l.PurchaseOrderItemId);

        foreach (var lineItem in order.Items)
        {
            if (!lineItemsByPurchaseOrderItemId.TryGetValue(lineItem.Id, out var input)
                || input.SellingPrice < 0 || input.DeliveryCharge < 0 || input.OtherCharge < 0)
            {
                return ServiceResult.Failure("A valid selling price, delivery charge, and other charge is required for every line item.");
            }
        }

        var receivedAt = DateTime.UtcNow;

        foreach (var lineItem in order.Items)
        {
            var product = await _unitOfWork.ProductItems.GetByIdAsync(lineItem.ProductItemId);
            if (product is null)
            {
                return ServiceResult.Failure($"Product #{lineItem.ProductItemId} no longer exists.");
            }

            var input = lineItemsByPurchaseOrderItemId[lineItem.Id];
            var unitPrice = input.SellingPrice + input.DeliveryCharge + input.OtherCharge;
            lineItem.SellingPrice = input.SellingPrice;
            lineItem.DeliveryCharge = input.DeliveryCharge;
            lineItem.OtherCharge = input.OtherCharge;

            await _unitOfWork.ProductBatches.AddAsync(new ProductBatch
            {
                ProductItemId = lineItem.ProductItemId,
                PurchaseOrderItemId = lineItem.Id,
                BatchNumber = order.OrderNumber,
                QuantityPurchased = lineItem.Quantity,
                QuantityRemaining = lineItem.Quantity,
                CostPrice = lineItem.UnitCost,
                DeliveryCharge = input.DeliveryCharge,
                OtherCharge = input.OtherCharge,
                UnitPrice = unitPrice,
                PurchaseDate = receivedAt
            });

            // Keep the storefront price in sync with the price just set, so the admin doesn't
            // have to separately re-enter it on the product's own Edit page for it to appear
            // on the shop — this is the price customers will actually be charged.
            product.StorefrontPrice = unitPrice;
            product.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.ProductItems.Update(product);
        }

        order.Status = PurchaseOrderStatus.Received;
        order.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.PurchaseOrders.Update(order);

        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ReturnAsync(CreatePurchaseReturnDto dto)
    {
        if (dto.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length > 500)
            return ServiceResult.Failure("A return reference and reason (up to 500 characters) are required. Reload the form if necessary.");
        if (dto.Items.Count == 0 || dto.Items.Any(i => i.Quantity < 0)
            || dto.Items.Select(i => i.PurchaseOrderItemId).Distinct().Count() != dto.Items.Count)
            return ServiceResult.Failure("Enter valid return quantities without duplicate lines.");
        var selected = dto.Items.Where(i => i.Quantity > 0).ToList();
        if (selected.Count == 0)
            return ServiceResult.Failure("Enter a return quantity for at least one product.");

        // Prevent simultaneous returns from both consuming the same available stock.
        await using var transaction = await _unitOfWork.BeginSerializableTransactionAsync();
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(dto.PurchaseOrderId);
        if (order is null || order.Status != PurchaseOrderStatus.Received)
            return ServiceResult.Failure("Only received purchase orders can be returned.");
        if (order.Returns.Any(r => r.RequestId == dto.RequestId))
            return ServiceResult.Success();

        foreach (var line in dto.Items)
        {
            var item = order.Items.FirstOrDefault(i => i.Id == line.PurchaseOrderItemId);
            if (item?.Batch is null)
                return ServiceResult.Failure("A selected line does not belong to this received order.");
            var returned = order.Returns.SelectMany(r => r.Items).Where(i => i.PurchaseOrderItemId == item.Id).Sum(i => i.Quantity);
            var available = Math.Max(0, Math.Min(item.Quantity - returned, item.Batch.QuantityRemaining));
            if (line.Quantity > available)
                return ServiceResult.Failure($"Only {available} of '{item.ProductItem.Name}' can be returned. Stock may have changed; review the quantities.");
        }

        var purchaseReturn = new PurchaseReturn { RequestId = dto.RequestId, Reason = dto.Reason.Trim(), ReturnDate = DateTime.UtcNow };
        foreach (var line in selected)
        {
            var item = order.Items.Single(i => i.Id == line.PurchaseOrderItemId);
            purchaseReturn.Items.Add(new PurchaseReturnItem
            {
                PurchaseOrderItemId = item.Id, Quantity = line.Quantity, UnitCost = item.Batch!.CostPrice,
                ProductName = item.ProductItem.Name, Sku = item.ProductItem.Sku
            });
            item.Batch.QuantityRemaining -= line.Quantity;
            item.Batch.UpdatedAt = DateTime.UtcNow;
        }
        order.Returns.Add(purchaseReturn);
        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CancelAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdAsync(id);
        if (order is null)
        {
            return ServiceResult.Failure("Purchase order not found.");
        }

        if (order.Status == PurchaseOrderStatus.Received)
        {
            return ServiceResult.Failure("A received purchase order cannot be cancelled.");
        }

        order.Status = PurchaseOrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.PurchaseOrders.Update(order);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<PurchaseOrderDto>> UpdateSupplierPaymentAsync(
        int purchaseOrderId, SupplierPaymentStatus paymentStatus, DateTime? followUpDate, decimal? balanceAmount, PaymentMethod paymentMethod)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithItemsAsync(purchaseOrderId);
        if (order is null)
        {
            return ServiceResult<PurchaseOrderDto>.Failure("Purchase order not found.");
        }

        if (paymentStatus != SupplierPaymentStatus.Paid)
        {
            if (followUpDate is null)
            {
                return ServiceResult<PurchaseOrderDto>.Failure("A follow-up date is required for partial payment or unpaid orders.");
            }

            if (balanceAmount is null || balanceAmount <= 0)
            {
                return ServiceResult<PurchaseOrderDto>.Failure("A balance amount greater than 0 is required for partial payment or unpaid orders.");
            }
        }

        order.PaymentStatus = paymentStatus;
        order.FollowUpDate = paymentStatus == SupplierPaymentStatus.Paid ? null : followUpDate;
        order.BalanceAmount = paymentStatus == SupplierPaymentStatus.Paid ? null : balanceAmount;
        order.PaymentMethod = paymentMethod;
        order.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.PurchaseOrders.Update(order);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<PurchaseOrderDto>.Success(order.ToDto());
    }

    private async Task<string> GenerateUniqueOrderNumberAsync()
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = $"PO-{datePart}-{Random.Shared.Next(1000, 9999)}";
            if ((await _unitOfWork.PurchaseOrders.FindAsync(o => o.OrderNumber == candidate)).Count == 0)
            {
                return candidate;
            }
        }
        return $"PO-{datePart}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }
}
