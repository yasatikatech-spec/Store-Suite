using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/sales")]
public sealed class AdminSalesController(
    ISaleService saleService,
    IProductBatchService batchService,
    ApplicationDbContext dbContext,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<SaleDto>>> GetPaged(string? search = null, int page = 1, int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        var paged = await saleService.GetPagedAsync(search, page, Math.Clamp(pageSize, 1, 200));
        if (BuiltInRoles.IsStaffOnly(User))
        {
            foreach (var s in paged.Items) RedactSaleCosts(s);
        }
        return Ok(paged);
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var batches = await batchService.GetSellableBatchesAsync();
        if (BuiltInRoles.IsStaffOnly(User))
        {
            foreach (var b in batches) b.CostPrice = 0m;
        }

        var batchIds = batches.Select(b => b.Id).ToList();
        var productIds = batches.Select(b => b.ProductItemId).Distinct().ToList();
        var serialTypeIds = (await dbContext.ProductTypes.AsNoTracking()
            .Where(t => t.TracksSerial)
            .Select(t => t.Id)
            .ToListAsync()).ToHashSet();

        var itemTypeMap = await dbContext.ProductItems.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.ProductTypeId);

        var inStockSerials = await dbContext.VariantSerials.AsNoTracking()
            .Where(s => s.Status == VariantSerialStatus.InStock && s.ProductBatchId.HasValue && batchIds.Contains(s.ProductBatchId.Value))
            .Select(s => new { BatchId = s.ProductBatchId!.Value, s.SerialNumber })
            .ToListAsync();

        var serialsByBatch = inStockSerials
            .GroupBy(x => x.BatchId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.SerialNumber).OrderBy(s => s).ToList());

        var enrichedBatches = batches.Select(b => new
        {
            b.Id,
            b.ProductItemId,
            b.ProductItemSku,
            b.ProductBarcode,
            b.ProductItemName,
            b.ProductTypeName,
            b.ImageUrl,
            b.BatchNumber,
            b.QuantityPurchased,
            b.QuantityRemaining,
            b.CostPrice,
            b.DeliveryCharge,
            b.OtherCharge,
            b.UnitPrice,
            b.GstRate,
            b.PurchaseDate,
            tracksSerial = itemTypeMap.TryGetValue(b.ProductItemId, out var ptId) && serialTypeIds.Contains(ptId),
            availableSerials = serialsByBatch.GetValueOrDefault(b.Id, new List<string>())
        });

        return Ok(new { batches = enrichedBatches });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var sale = await saleService.GetByIdAsync(id);
        if (sale is null) return NotFound();
        if (BuiltInRoles.IsStaffOnly(User)) RedactSaleCosts(sale);
        var returns = await saleService.GetReturnsBySaleIdAsync(id);
        return Ok(new { sale, returns });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> Create(SaleDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();

        var batchIds = dto.Items.Select(i => i.ProductBatchId).Distinct().ToList();
        var batchInfo = await dbContext.ProductBatches.AsNoTracking()
            .Include(b => b.ProductItem)
                .ThenInclude(pi => pi.ProductType)
            .Where(b => batchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id);

        var serialsToSell = new List<(int ProductBatchId, string SerialNumber, VariantSerial Serial)>();
        foreach (var item in dto.Items)
        {
            if (!batchInfo.TryGetValue(item.ProductBatchId, out var batch)) continue;
            var tracksSerial = batch.ProductItem?.ProductType?.TracksSerial ?? false;
            var serials = (item.SerialNumbers ?? [])
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();

            if (tracksSerial)
            {
                var expectedCount = (int)Math.Round(item.Quantity, MidpointRounding.AwayFromZero);
                if (serials.Count != expectedCount)
                {
                    return Problem(
                        statusCode: 400,
                        title: "Serial numbers required",
                        detail: $"'{batch.ProductItem?.Name}' requires {expectedCount} serial number(s), but {serials.Count} were provided.");
                }
            }

            if (serials.Count > 0)
            {
                if (serials.Distinct(StringComparer.OrdinalIgnoreCase).Count() != serials.Count)
                {
                    return Problem(
                        statusCode: 400,
                        title: "Duplicate serial number",
                        detail: $"Duplicate serial numbers were entered for '{batch.ProductItem?.Name}'.");
                }

                var found = await dbContext.VariantSerials
                    .Where(s => s.ProductBatchId == item.ProductBatchId && s.Status == VariantSerialStatus.InStock && serials.Contains(s.SerialNumber))
                    .ToListAsync();
                if (found.Count != serials.Count)
                {
                    var foundSet = found.Select(f => f.SerialNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var missing = serials.First(s => !foundSet.Contains(s));
                    return Problem(
                        statusCode: 400,
                        title: "Invalid serial number",
                        detail: $"Serial number '{missing}' is not in stock for batch '{batch.BatchNumber}'.");
                }
                foreach (var f in found) serialsToSell.Add((item.ProductBatchId, f.SerialNumber, f));
            }
        }

        var result = await saleService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create sale failed", detail: result.Error);

        if (serialsToSell.Count > 0 && result.Data is not null)
        {
            foreach (var (bId, _, serialEntity) in serialsToSell)
            {
                var matchedSaleItem = result.Data.Items.FirstOrDefault(i => i.ProductBatchId == bId);
                serialEntity.Status = VariantSerialStatus.Sold;
                serialEntity.SaleItemId = matchedSaleItem?.Id;
                serialEntity.UpdatedAt = DateTime.UtcNow;
            }
            await dbContext.SaveChangesAsync();
        }

        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> Update(int id, SaleDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await saleService.UpdateAsync(id, dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update sale failed", detail: result.Error);
        if (BuiltInRoles.IsStaffOnly(User) && result.Data is not null) RedactSaleCosts(result.Data);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}/payment")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> UpdatePayment(int id, UpdateSalePaymentRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await saleService.UpdatePaymentStatusAsync(
            id, request.PaymentStatus, request.FollowUpDate, request.BalanceAmount, request.PaymentMethod);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Payment update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/return")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleReturnResultDto>> ProcessReturn(int id, CreateSaleReturnDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.SaleId = id;
        var result = await saleService.ProcessReturnAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Return failed", detail: result.Error);

        foreach (var retItem in dto.Lines)
        {
            var soldSerials = await dbContext.VariantSerials
                .Where(s => s.SaleItemId == retItem.SaleItemId && s.Status == VariantSerialStatus.Sold)
                .OrderBy(s => s.Id)
                .Take((int)Math.Ceiling(retItem.Quantity))
                .ToListAsync();
            foreach (var s in soldSerials)
            {
                s.Status = VariantSerialStatus.InStock;
                s.SaleItemId = null;
                s.UpdatedAt = DateTime.UtcNow;
            }
        }
        await dbContext.SaveChangesAsync();

        return Ok(result.Data);
    }

    [HttpPost("{id:int}/exchange")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleReturnResultDto>> ProcessExchange(int id, CreateSaleExchangeDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.SaleId = id;
        var result = await saleService.ProcessExchangeAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Exchange failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await saleService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private static void RedactSaleCosts(SaleDto sale)
    {
        foreach (var item in sale.Items) item.UnitCost = 0m;
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Sales);

    public sealed record UpdateSalePaymentRequest(
        PaymentStatus PaymentStatus,
        DateTime? FollowUpDate,
        decimal? BalanceAmount,
        PaymentMethod PaymentMethod);
}
