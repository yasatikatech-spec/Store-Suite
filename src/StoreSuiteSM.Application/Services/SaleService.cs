using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class SaleService : ISaleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStoreSettingsService? _storeSettingsService;
    private readonly ITenantContext? _tenantContext;

    public SaleService(IUnitOfWork unitOfWork, IStoreSettingsService? storeSettingsService = null, ITenantContext? tenantContext = null)
    {
        _unitOfWork = unitOfWork;
        _storeSettingsService = storeSettingsService;
        _tenantContext = tenantContext;
    }

    private async Task<bool> IsGstEnabledAsync()
    {
        if (_tenantContext?.CurrentTenant?.AllowedModules?.Contains(AppModule.Gst, StringComparer.OrdinalIgnoreCase) == true)
        {
            return true;
        }
        return _storeSettingsService is not null && (await _storeSettingsService.GetAsync()).GstEnabled;
    }

    public async Task<IReadOnlyList<SaleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sales = await _unitOfWork.Sales.GetAllWithItemsAsync(cancellationToken);
        return sales.Select(s => s.ToDto()).ToList();
    }

    public async Task<PagedResult<SaleDto>> GetPagedAsync(string? search, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.Sales.GetPagedWithItemsAsync(search, page, pageSize);
        return new PagedResult<SaleDto>
        {
            Items = items.Select(s => s.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<SaleDto?> GetByIdAsync(int id)
    {
        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(id);
        return sale?.ToDto();
    }

    public async Task<ServiceResult<SaleDto>> CreateAsync(SaleDto dto)
    {
        if (dto.Items.Count == 0)
        {
            return ServiceResult<SaleDto>.Failure("A sale must have at least one line item.");
        }

        if ((await _unitOfWork.Sales.FindAsync(s => s.InvoiceNumber == dto.InvoiceNumber)).Count > 0)
        {
            return ServiceResult<SaleDto>.Failure($"Invoice number '{dto.InvoiceNumber}' is already in use.");
        }

        if (dto.PaymentStatus != PaymentStatus.Received)
        {
            if (dto.FollowUpDate is null)
            {
                return ServiceResult<SaleDto>.Failure("A follow-up date is required for partial payment or credit sales.");
            }

            if (dto.BalanceAmount is null || dto.BalanceAmount <= 0)
            {
                return ServiceResult<SaleDto>.Failure("A balance amount greater than 0 is required for partial payment or credit sales.");
            }
        }

        var batches = new Dictionary<int, ProductBatch>();
        foreach (var lineItem in dto.Items)
        {
            var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(lineItem.ProductBatchId);
            if (batch is null)
            {
                return ServiceResult<SaleDto>.Failure($"Batch #{lineItem.ProductBatchId} does not exist.");
            }

            var tracksStock = batch.ProductItem?.ProductType?.TracksStock ?? true;
            var totalRequested = dto.Items.Where(i => i.ProductBatchId == batch.Id).Sum(i => i.Quantity);
            if (tracksStock && totalRequested > batch.QuantityRemaining)
            {
                return ServiceResult<SaleDto>.Failure(
                    $"Insufficient stock in batch '{batch.BatchNumber}' for '{batch.ProductItem!.Name}'. Available: {batch.QuantityRemaining}, requested: {totalRequested}.");
            }

            if (lineItem.Discount < 0 || lineItem.Discount > lineItem.Quantity * lineItem.UnitPrice)
            {
                return ServiceResult<SaleDto>.Failure(
                    $"Discount for '{batch.ProductItem.Name}' must be between 0 and the line amount.");
            }

            batches[batch.Id] = batch;
        }

        if (dto.DeliveryCharge < 0)
        {
            return ServiceResult<SaleDto>.Failure("Delivery charge cannot be negative.");
        }

        var sale = new Sale
        {
            InvoiceNumber = dto.InvoiceNumber,
            CustomerName = dto.CustomerName,
            SaleDate = dto.SaleDate,
            PaymentStatus = dto.PaymentStatus,
            FollowUpDate = dto.PaymentStatus == PaymentStatus.Received ? null : dto.FollowUpDate,
            BalanceAmount = dto.PaymentStatus == PaymentStatus.Received ? null : dto.BalanceAmount,
            DeliveryCharge = dto.DeliveryCharge
        };

        var gstEnabled = await IsGstEnabledAsync();

        foreach (var lineItem in dto.Items)
        {
            var batch = batches[lineItem.ProductBatchId];
            var lineNet = lineItem.Quantity * lineItem.UnitPrice - lineItem.Discount;
            var gstRate = gstEnabled
                ? (lineItem.GstRate > 0m ? lineItem.GstRate : (batch.ProductItem?.GstRate ?? 0m))
                : 0m;
            var taxAmount = gstEnabled && gstRate > 0m
                ? Math.Round(lineNet * gstRate / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            sale.Items.Add(new SaleItem
            {
                ProductBatchId = lineItem.ProductBatchId,
                ItemName = batch.ProductItem?.Name ?? string.Empty,
                Quantity = lineItem.Quantity,
                UnitPrice = lineItem.UnitPrice,
                UnitCost = batch.CostPrice,
                Discount = lineItem.Discount,
                GstRate = gstRate,
                TaxAmount = taxAmount
            });

            if (batch.ProductItem?.ProductType?.TracksStock ?? true)
            {
                batch.QuantityRemaining -= lineItem.Quantity;
            }
        }

        foreach (var batch in batches.Values)
        {
            _unitOfWork.ProductBatches.Update(batch);
        }

        await _unitOfWork.Sales.AddAsync(sale);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.Sales.GetByIdWithItemsAsync(sale.Id);
        return ServiceResult<SaleDto>.Success(created!.ToDto());
    }

    public async Task<ServiceResult<SaleDto>> UpdateAsync(int id, SaleDto dto)
    {
        if (dto.Items.Count == 0)
        {
            return ServiceResult<SaleDto>.Failure("A sale must have at least one line item.");
        }

        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(id);
        if (sale is null)
        {
            return ServiceResult<SaleDto>.Failure("Sale not found.");
        }

        if ((await _unitOfWork.SaleReturns.FindAsync(r => r.SaleId == id)).Count > 0)
        {
            return ServiceResult<SaleDto>.Failure("Cannot edit a sale that already has returns.");
        }

        var batches = new Dictionary<int, ProductBatch>();
        foreach (var oldItem in sale.Items)
        {
            if (!batches.TryGetValue(oldItem.ProductBatchId, out var oldBatch))
            {
                oldBatch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(oldItem.ProductBatchId);
                if (oldBatch is not null) batches[oldItem.ProductBatchId] = oldBatch;
            }
            if (oldBatch is not null && (oldBatch.ProductItem?.ProductType?.TracksStock ?? true))
            {
                oldBatch.QuantityRemaining += oldItem.Quantity;
            }
        }

        foreach (var lineItem in dto.Items)
        {
            if (!batches.TryGetValue(lineItem.ProductBatchId, out var batch))
            {
                batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(lineItem.ProductBatchId);
                if (batch is null)
                {
                    return ServiceResult<SaleDto>.Failure($"Batch #{lineItem.ProductBatchId} does not exist.");
                }
                batches[lineItem.ProductBatchId] = batch;
            }

            var tracksStock = batch.ProductItem?.ProductType?.TracksStock ?? true;
            var totalRequested = dto.Items.Where(i => i.ProductBatchId == batch.Id).Sum(i => i.Quantity);
            if (tracksStock && totalRequested > batch.QuantityRemaining)
            {
                return ServiceResult<SaleDto>.Failure(
                    $"Insufficient stock in batch '{batch.BatchNumber}' for '{batch.ProductItem!.Name}'. Available: {batch.QuantityRemaining}, requested: {totalRequested}.");
            }

            if (lineItem.Discount < 0 || lineItem.Discount > lineItem.Quantity * lineItem.UnitPrice)
            {
                return ServiceResult<SaleDto>.Failure(
                    $"Discount for '{batch.ProductItem!.Name}' must be between 0 and the line amount.");
            }
        }

        var gstEnabled = await IsGstEnabledAsync();

        sale.Items.Clear();
        foreach (var lineItem in dto.Items)
        {
            var batch = batches[lineItem.ProductBatchId];
            var lineNet = lineItem.Quantity * lineItem.UnitPrice - lineItem.Discount;
            var gstRate = gstEnabled
                ? (lineItem.GstRate > 0m ? lineItem.GstRate : (batch.ProductItem?.GstRate ?? 0m))
                : 0m;
            var taxAmount = gstRate > 0m
                ? Math.Round(lineNet * gstRate / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            sale.Items.Add(new SaleItem
            {
                ProductBatchId = lineItem.ProductBatchId,
                ItemName = batch.ProductItem?.Name ?? string.Empty,
                Quantity = lineItem.Quantity,
                UnitPrice = lineItem.UnitPrice,
                UnitCost = batch.CostPrice,
                Discount = lineItem.Discount,
                GstRate = gstRate,
                TaxAmount = taxAmount
            });

            if (batch.ProductItem?.ProductType?.TracksStock ?? true)
            {
                batch.QuantityRemaining -= lineItem.Quantity;
            }
        }

        sale.CustomerName = string.IsNullOrWhiteSpace(dto.CustomerName) ? "Walk-in Customer" : dto.CustomerName.Trim();
        sale.SaleDate = dto.SaleDate;
        sale.DeliveryCharge = dto.DeliveryCharge;
        sale.PaymentStatus = dto.PaymentStatus;
        sale.PaymentMethod = dto.PaymentMethod;
        sale.FollowUpDate = dto.FollowUpDate;
        sale.BalanceAmount = dto.PaymentStatus == PaymentStatus.Received ? 0m : dto.BalanceAmount;
        sale.UpdatedAt = DateTime.UtcNow;

        foreach (var batch in batches.Values)
        {
            _unitOfWork.ProductBatches.Update(batch);
        }

        _unitOfWork.Sales.Update(sale);
        await _unitOfWork.SaveChangesAsync();

        var updated = await _unitOfWork.Sales.GetByIdWithItemsAsync(sale.Id);
        return ServiceResult<SaleDto>.Success(updated!.ToDto());
    }

    public async Task<ServiceResult<SaleDto>> UpdatePaymentStatusAsync(int saleId, PaymentStatus paymentStatus, DateTime? followUpDate, decimal? balanceAmount, PaymentMethod paymentMethod)
    {
        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(saleId);
        if (sale is null)
        {
            return ServiceResult<SaleDto>.Failure("Sale not found.");
        }

        if (paymentStatus != PaymentStatus.Received)
        {
            if (followUpDate is null)
            {
                return ServiceResult<SaleDto>.Failure("A follow-up date is required for partial payment or credit sales.");
            }

            if (balanceAmount is null || balanceAmount <= 0)
            {
                return ServiceResult<SaleDto>.Failure("A balance amount greater than 0 is required for partial payment or credit sales.");
            }
        }

        sale.PaymentStatus = paymentStatus;
        sale.FollowUpDate = paymentStatus == PaymentStatus.Received ? null : followUpDate;
        sale.BalanceAmount = paymentStatus == PaymentStatus.Received ? null : balanceAmount;
        sale.PaymentMethod = paymentMethod;
        sale.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Sales.Update(sale);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<SaleDto>.Success(sale.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(id);
        if (sale is null)
        {
            return ServiceResult.Failure("Sale not found.");
        }

        // The ConvertedSaleId FK is Restrict, so leaving this unchecked would surface as an
        // unhandled DbUpdateException instead of the normal friendly TempData error.
        var sourceEstimation = (await _unitOfWork.SaleEstimations.FindAsync(e => e.ConvertedSaleId == id)).FirstOrDefault();
        if (sourceEstimation is not null)
        {
            return ServiceResult.Failure($"Cannot delete this sale — it was created from Estimate #{sourceEstimation.EstimateNumber}.");
        }

        // The stock-restore loop below restores every line's full Quantity, unaware of any partial
        // returns already recorded against it - allowing this would silently over-restore stock
        // (double-counting whatever a SaleReturn already put back).
        var existingReturns = await _unitOfWork.SaleReturns.GetBySaleIdAsync(id);
        if (existingReturns.Count > 0)
        {
            return ServiceResult.Failure("Cannot delete this sale — it has recorded returns/exchanges against it.");
        }

        foreach (var lineItem in sale.Items)
        {
            var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(lineItem.ProductBatchId);
            if (batch is not null)
            {
                batch.QuantityRemaining += lineItem.Quantity;
                _unitOfWork.ProductBatches.Update(batch);
            }
        }

        _unitOfWork.Sales.Remove(sale);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<SaleReturnResultDto>> ProcessReturnAsync(CreateSaleReturnDto dto)
    {
        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(dto.SaleId);
        if (sale is null)
        {
            return ServiceResult<SaleReturnResultDto>.Failure("Sale not found.");
        }

        var batchUpdates = new Dictionary<int, ProductBatch>();
        var buildResult = await BuildReturnEntityAsync(sale, dto.Lines, dto.Reason, dto.RefundAmount, dto.RefundMethod, batchUpdates);
        if (!buildResult.Succeeded)
        {
            return ServiceResult<SaleReturnResultDto>.Failure(buildResult.Error!);
        }

        var saleReturn = buildResult.Data!;

        foreach (var batch in batchUpdates.Values)
        {
            _unitOfWork.ProductBatches.Update(batch);
        }

        await _unitOfWork.SaleReturns.AddAsync(saleReturn);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<SaleReturnResultDto>.Success(new SaleReturnResultDto
        {
            SaleReturnId = saleReturn.Id,
            RefundAmount = dto.RefundAmount,
            NewItemsTotal = 0,
            SettlementAmount = -dto.RefundAmount
        });
    }

    public async Task<ServiceResult<SaleReturnResultDto>> ProcessExchangeAsync(CreateSaleExchangeDto dto)
    {
        if (dto.NewItems.Count == 0)
        {
            return ServiceResult<SaleReturnResultDto>.Failure("Add at least one new item for the exchange.");
        }

        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(dto.SaleId);
        if (sale is null)
        {
            return ServiceResult<SaleReturnResultDto>.Failure("Sale not found.");
        }

        var batchUpdates = new Dictionary<int, ProductBatch>();
        var buildResult = await BuildReturnEntityAsync(sale, dto.ReturnLines, dto.Reason, dto.RefundAmount, dto.RefundMethod, batchUpdates);
        if (!buildResult.Succeeded)
        {
            return ServiceResult<SaleReturnResultDto>.Failure(buildResult.Error!);
        }

        var saleReturn = buildResult.Data!;
        saleReturn.Type = SaleReturnType.Exchange;

        decimal newItemsTotal = 0;
        foreach (var newItem in dto.NewItems)
        {
            if (newItem.Quantity <= 0)
            {
                return ServiceResult<SaleReturnResultDto>.Failure("New item quantity must be greater than 0.");
            }

            if (!batchUpdates.TryGetValue(newItem.ProductBatchId, out var batch))
            {
                batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(newItem.ProductBatchId);
                if (batch is null)
                {
                    return ServiceResult<SaleReturnResultDto>.Failure($"Batch #{newItem.ProductBatchId} does not exist.");
                }
                batchUpdates[newItem.ProductBatchId] = batch;
            }

            // batchUpdates is shared with the return side above, so if this exchange returns into
            // the SAME batch it's buying from, QuantityRemaining here already reflects that restock.
            var tracksStock = batch.ProductItem?.ProductType?.TracksStock ?? true;
            var totalRequestedFromBatch = dto.NewItems.Where(i => i.ProductBatchId == newItem.ProductBatchId).Sum(i => i.Quantity);
            if (tracksStock && totalRequestedFromBatch > batch.QuantityRemaining)
            {
                return ServiceResult<SaleReturnResultDto>.Failure(
                    $"Insufficient stock in batch '{batch.BatchNumber}' for '{batch.ProductItem!.Name}'. Available: {batch.QuantityRemaining}, requested: {totalRequestedFromBatch}.");
            }

            if (newItem.Discount < 0 || newItem.Discount > newItem.Quantity * newItem.UnitPrice)
            {
                return ServiceResult<SaleReturnResultDto>.Failure($"Discount for '{batch.ProductItem.Name}' must be between 0 and the line amount.");
            }

            var lineNet = newItem.Quantity * newItem.UnitPrice - newItem.Discount;
            var gstRate = _storeSettingsService is not null && (await _storeSettingsService.GetAsync()).GstEnabled
                ? (batch.ProductItem?.GstRate ?? 0m)
                : 0m;
            var taxAmount = gstRate > 0m
                ? Math.Round(lineNet * gstRate / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            sale.Items.Add(new SaleItem
            {
                ProductBatchId = newItem.ProductBatchId,
                ItemName = batch.ProductItem?.Name ?? string.Empty,
                Quantity = newItem.Quantity,
                UnitPrice = newItem.UnitPrice,
                UnitCost = batch.CostPrice,
                Discount = newItem.Discount,
                GstRate = gstRate,
                TaxAmount = taxAmount
            });

            if (tracksStock)
            {
                batch.QuantityRemaining -= newItem.Quantity;
            }
            newItemsTotal += lineNet + taxAmount;
        }

        saleReturn.NewItemsTotal = newItemsTotal;

        foreach (var batch in batchUpdates.Values)
        {
            _unitOfWork.ProductBatches.Update(batch);
        }

        sale.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Sales.Update(sale);
        await _unitOfWork.SaleReturns.AddAsync(saleReturn);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<SaleReturnResultDto>.Success(new SaleReturnResultDto
        {
            SaleReturnId = saleReturn.Id,
            RefundAmount = dto.RefundAmount,
            NewItemsTotal = newItemsTotal,
            SettlementAmount = newItemsTotal - dto.RefundAmount
        });
    }

    public async Task<IReadOnlyList<SaleReturnDto>> GetReturnsBySaleIdAsync(int saleId)
    {
        var returns = await _unitOfWork.SaleReturns.GetBySaleIdAsync(saleId);
        return returns.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Validates and builds (but does not persist) a SaleReturn for the given lines,
    /// restoring stock into the shared batchUpdates map as it goes - shared by ProcessReturnAsync
    /// and ProcessExchangeAsync so both enforce identical rules.</summary>
    private async Task<ServiceResult<SaleReturn>> BuildReturnEntityAsync(
        Sale sale, List<ReturnLineDto> lines, string? reason, decimal refundAmount, PaymentMethod refundMethod, Dictionary<int, ProductBatch> batchUpdates)
    {
        if (lines.Count == 0)
        {
            return ServiceResult<SaleReturn>.Failure("Select at least one item to return.");
        }

        if (refundAmount < 0)
        {
            return ServiceResult<SaleReturn>.Failure("Refund amount cannot be negative.");
        }

        var saleReturn = new SaleReturn
        {
            SaleId = sale.Id,
            Reason = reason,
            RefundAmount = refundAmount,
            RefundMethod = refundMethod
        };

        foreach (var line in lines)
        {
            if (line.Quantity <= 0)
            {
                return ServiceResult<SaleReturn>.Failure("Return quantity must be greater than 0.");
            }

            var saleItem = sale.Items.FirstOrDefault(i => i.Id == line.SaleItemId);
            if (saleItem is null)
            {
                return ServiceResult<SaleReturn>.Failure($"Sale item #{line.SaleItemId} does not belong to this sale.");
            }

            var alreadyReturned = saleItem.ReturnItems.Sum(r => r.Quantity);
            var maxReturnable = saleItem.Quantity - alreadyReturned;
            if (line.Quantity > maxReturnable)
            {
                return ServiceResult<SaleReturn>.Failure(
                    $"Cannot return {line.Quantity} of '{saleItem.ProductBatch.ProductItem.Name}' — only {maxReturnable} left to return.");
            }

            saleReturn.Items.Add(new SaleReturnItem
            {
                SaleItemId = saleItem.Id,
                Quantity = line.Quantity
            });

            if (!batchUpdates.TryGetValue(saleItem.ProductBatchId, out var batch))
            {
                batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(saleItem.ProductBatchId);
                if (batch is null)
                {
                    return ServiceResult<SaleReturn>.Failure($"Batch #{saleItem.ProductBatchId} no longer exists.");
                }
                batchUpdates[saleItem.ProductBatchId] = batch;
            }

            batch.QuantityRemaining += line.Quantity;
        }

        return ServiceResult<SaleReturn>.Success(saleReturn);
    }
}
