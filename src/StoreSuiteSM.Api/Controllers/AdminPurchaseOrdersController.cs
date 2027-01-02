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
using StoreSuiteSM.Infrastructure.Services;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/purchase-orders")]
public sealed class AdminPurchaseOrdersController(
    IPurchaseOrderService purchaseOrderService,
    IProductItemService productItemService,
    IProductVariantService productVariantService,
    ICategoryService categoryService,
    IProductTypeService productTypeService,
    ApplicationDbContext dbContext,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PurchaseOrderDto>>> GetPaged(string? search = null, int page = 1, int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await purchaseOrderService.GetPagedAsync(search, page, Math.Clamp(pageSize, 1, 200)));
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var products = await productItemService.GetAllAsync();
        var productGroups = (await productVariantService.GetAllGroupsAsync()).Where(g => g.IsActive).ToList();
        var groupedVariantIds = productGroups.SelectMany(g => g.Variants).Select(v => v.Id).ToHashSet();
        var serialTypeIds = (await dbContext.ProductTypes.AsNoTracking().Where(t => t.TracksSerial).Select(t => t.Id).ToListAsync()).ToHashSet();

        foreach (var p in products.Where(p => p.IsActive && !groupedVariantIds.Contains(p.Id)))
        {
            productGroups.Add(new ProductGroupDto
            {
                Id = -p.Id,
                Name = p.Name,
                CategoryId = p.CategoryId,
                CategoryName = p.CategoryName,
                ProductTypeId = p.ProductTypeId,
                ProductTypeName = p.ProductTypeName,
                TracksSerial = serialTypeIds.Contains(p.ProductTypeId),
                GstRate = p.GstRate,
                HsnCode = p.HsnCode,
                IsActive = p.IsActive,
                Variants =
                [
                    new ProductVariantDto
                    {
                        Id = p.Id,
                        ProductId = -p.Id,
                        Sku = p.Sku,
                        Barcode = p.Barcode,
                        VariantName = p.Name,
                        ReorderLevel = p.ReorderLevel,
                        SellingPrice = p.StorefrontPrice ?? 0m,
                        StorefrontPrice = p.StorefrontPrice,
                        IsDefault = true,
                        IsActive = p.IsActive,
                        AttributeValues = p.AttributeValues.Select(av => new VariantAttributeSelectionDto
                        {
                            AttributeId = av.ProductTypeAttributeId,
                            AttributeName = av.AttributeName,
                            Value = av.Value ?? string.Empty
                        }).ToList()
                    }
                ]
            });
        }

        var recentOrders = await purchaseOrderService.GetPagedAsync(null, 1, 500);
        var suppliers = recentOrders.Items
            .Select(o => o.SupplierName.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Ok(new
        {
            products = products.Where(p => p.IsActive).Select(p => new
            {
                p.Id,
                p.Name,
                p.Sku,
                p.Barcode,
                p.GstRate,
                tracksSerial = serialTypeIds.Contains(p.ProductTypeId)
            }),
            productGroups,
            suppliers,
            partners = Array.Empty<object>()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrderDto>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var po = await purchaseOrderService.GetByIdAsync(id);
        return po is null ? NotFound() : Ok(po);
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> Create(PurchaseOrderDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create PO failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> Update(int id, PurchaseOrderDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await purchaseOrderService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update PO failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/receive")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Receive(int id, ReceivePoRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();

        var po = await dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Items)
                .ThenInclude(i => i.ProductItem)
                    .ThenInclude(pi => pi.ProductType)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (po is null) return NotFound();

        var serialsByLine = new Dictionary<int, List<string>>();
        var allNewSerials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var lineReq in request.LineItems)
        {
            var poItem = po.Items.FirstOrDefault(i => i.Id == lineReq.PurchaseOrderItemId);
            if (poItem is null) continue;

            var serials = (lineReq.SerialNumbers ?? [])
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();

            var tracksSerial = poItem.ProductItem?.ProductType?.TracksSerial ?? false;
            if (tracksSerial)
            {
                var expectedCount = (int)Math.Round(poItem.Quantity, MidpointRounding.AwayFromZero);
                if (serials.Count != expectedCount)
                {
                    return Problem(
                        statusCode: 400,
                        title: "Serial numbers required",
                        detail: $"'{poItem.ProductItem?.Name}' requires {expectedCount} serial number(s), but {serials.Count} were provided.");
                }
            }

            if (serials.Count > 0)
            {
                foreach (var sn in serials)
                {
                    if (!allNewSerials.Add(sn))
                    {
                        return Problem(
                            statusCode: 400,
                            title: "Duplicate serial number",
                            detail: $"Serial number '{sn}' is duplicated in this receipt.");
                    }
                }
                serialsByLine[poItem.Id] = serials;
            }
        }

        if (allNewSerials.Count > 0)
        {
            var existing = await dbContext.VariantSerials
                .Where(s => allNewSerials.Contains(s.SerialNumber))
                .Select(s => s.SerialNumber)
                .ToListAsync();
            if (existing.Count > 0)
            {
                return Problem(
                    statusCode: 400,
                    title: "Serial number already exists",
                    detail: $"Serial number '{existing[0]}' is already registered in inventory.");
            }
        }

        var result = await purchaseOrderService.ReceiveAsync(id, request.LineItems);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Receive failed", detail: result.Error);

        if (serialsByLine.Count > 0)
        {
            var batchesByPoItem = await dbContext.ProductBatches
                .Where(b => serialsByLine.Keys.Contains(b.PurchaseOrderItemId))
                .ToDictionaryAsync(b => b.PurchaseOrderItemId, b => b);

            var companyId = dbContext.CurrentCompanyId;
            foreach (var (poItemId, serials) in serialsByLine)
            {
                if (!batchesByPoItem.TryGetValue(poItemId, out var batch)) continue;
                var variantExists = await dbContext.ProductVariants.AnyAsync(v => v.Id == batch.ProductItemId);
                if (!variantExists) continue;

                foreach (var sn in serials)
                {
                    dbContext.VariantSerials.Add(new VariantSerial
                    {
                        CompanyId = companyId,
                        ProductVariantId = batch.ProductItemId,
                        ProductBatchId = batch.Id,
                        PurchaseOrderItemId = poItemId,
                        SerialNumber = sn,
                        Status = VariantSerialStatus.InStock
                    });
                }
            }
            await dbContext.SaveChangesAsync();
        }

        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.CancelAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Cancel failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("{id:int}/return")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Return(int id, CreatePurchaseReturnDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.PurchaseOrderId = id;
        var result = await purchaseOrderService.ReturnAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Return failed", detail: result.Error);
        return NoContent();
    }

    [HttpPut("{id:int}/supplier-payment")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> UpdateSupplierPayment(int id, UpdateSupplierPaymentRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.UpdateSupplierPaymentAsync(
            id, request.PaymentStatus, request.FollowUpDate, request.BalanceAmount, request.PaymentMethod);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Payment update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("resolve-csv-products")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<object>> ResolveCsvProducts(ResolveCsvProductsRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        if (request.Rows is null || request.Rows.Count == 0)
        {
            return Problem(statusCode: 400, title: "CSV import failed", detail: "No CSV rows were provided.");
        }

        var existingProducts = (await productItemService.GetAllAsync()).ToList();
        var categories = await categoryService.GetAllAsync();
        var productTypes = await productTypeService.GetAllAsync();
        var defaultCategory = categories.FirstOrDefault(c => c.Id == request.DefaultCategoryId && c.IsActive);

        var resolved = new List<ResolvedCsvProductItem>(request.Rows.Count);

        for (var i = 0; i < request.Rows.Count; i++)
        {
            var row = request.Rows[i];
            var skuTrimmed = row.Sku?.Trim();
            var barcodeTrimmed = row.Barcode?.Trim();
            var nameTrimmed = row.Name?.Trim() ?? string.Empty;

            var match = existingProducts.FirstOrDefault(p =>
                (!string.IsNullOrWhiteSpace(skuTrimmed) && string.Equals(p.Sku, skuTrimmed, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(barcodeTrimmed) && string.Equals(p.Barcode, barcodeTrimmed, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(nameTrimmed) && string.Equals(p.Name, nameTrimmed, StringComparison.OrdinalIgnoreCase)));

            if (match is not null)
            {
                resolved.Add(new ResolvedCsvProductItem(i, match.Id, match.Name, match.Sku, match.GstRate, false));
                continue;
            }

            if (string.IsNullOrWhiteSpace(nameTrimmed))
            {
                return Problem(
                    statusCode: 400,
                    title: "CSV import failed",
                    detail: $"Row {i + 1}: Product name is required for new products.");
            }

            CategoryDto? resolvedCategory = null;
            if (!string.IsNullOrWhiteSpace(row.CategoryName))
            {
                var catName = row.CategoryName.Trim();
                int? matchedTypeId = null;
                if (!string.IsNullOrWhiteSpace(row.ProductTypeName))
                {
                    var typeName = row.ProductTypeName.Trim();
                    matchedTypeId = productTypes
                        .FirstOrDefault(t => t.IsActive && string.Equals(t.Name, typeName, StringComparison.OrdinalIgnoreCase))
                        ?.Id;
                }

                resolvedCategory = (matchedTypeId.HasValue
                    ? categories.FirstOrDefault(c => c.IsActive && c.ProductTypeId == matchedTypeId.Value && string.Equals(c.Name, catName, StringComparison.OrdinalIgnoreCase))
                    : null)
                    ?? categories.FirstOrDefault(c => c.IsActive && string.Equals(c.Name, catName, StringComparison.OrdinalIgnoreCase));
            }

            resolvedCategory ??= defaultCategory;
            if (resolvedCategory is null)
            {
                return Problem(
                    statusCode: 400,
                    title: "CSV import failed",
                    detail: $"Row {i + 1} ({nameTrimmed}): Category '{row.CategoryName}' was not found and no default category is selected.");
            }

            var createResult = await productItemService.CreateAsync(new ProductItemDto
            {
                Name = nameTrimmed,
                Sku = skuTrimmed ?? string.Empty,
                Barcode = string.IsNullOrWhiteSpace(barcodeTrimmed) ? null : barcodeTrimmed,
                CategoryId = resolvedCategory.Id,
                ProductTypeId = resolvedCategory.ProductTypeId,
                ReorderLevel = Math.Max(0, row.ReorderLevel ?? 5),
                GstRate = Math.Max(0m, row.GstRate ?? 0m),
                HsnCode = string.IsNullOrWhiteSpace(row.HsnCode) ? null : row.HsnCode.Trim(),
                IsActive = true
            });

            if (!createResult.Succeeded || createResult.Data is null)
            {
                return Problem(
                    statusCode: 400,
                    title: "CSV import failed",
                    detail: $"Row {i + 1} ({nameTrimmed}): {createResult.Error ?? "Failed to create product."}");
            }

            var created = createResult.Data;
            existingProducts.Add(created);
            resolved.Add(new ResolvedCsvProductItem(i, created.Id, created.Name, created.Sku, created.GstRate, true));
        }

        return Ok(new { items = resolved });
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.PurchaseOrders);

    public sealed record ReceivePoRequest(List<ReceivePurchaseOrderLineItemDto> LineItems);
    public sealed record UpdateSupplierPaymentRequest(
        SupplierPaymentStatus PaymentStatus,
        DateTime? FollowUpDate,
        decimal? BalanceAmount,
        PaymentMethod PaymentMethod);
    public sealed record ResolveCsvProductsRequest(
        int DefaultProductTypeId,
        int DefaultCategoryId,
        List<CsvProductRowRequest> Rows);
    public sealed record CsvProductRowRequest(
        string? Sku,
        string? Barcode,
        string? Name,
        string? CategoryName,
        string? ProductTypeName,
        decimal? GstRate,
        string? HsnCode,
        int? ReorderLevel);
    public sealed record ResolvedCsvProductItem(
        int Index,
        int ProductId,
        string Name,
        string Sku,
        decimal GstRate,
        bool IsNew);
}
