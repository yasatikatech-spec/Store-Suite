using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/backup")]
public sealed class AdminBackupController(
    ApplicationDbContext dbContext,
    ITenantContext tenantContext,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> DownloadBackup(CancellationToken cancellationToken)
    {
        if (!await rolePermissionService.HasAccessAsync(User, AppModule.Roles) || BuiltInRoles.IsStaffOnly(User))
        {
            return Forbid();
        }

        var snapshot = new
        {
            exportedAtUtc = DateTime.UtcNow,
            tenantSlug = tenantContext.CurrentTenant?.Slug ?? "default",
            storeSettings = await dbContext.StoreSettings.AsNoTracking().ToListAsync(cancellationToken),
            productTypes = await dbContext.ProductTypes.AsNoTracking().ToListAsync(cancellationToken),
            categories = await dbContext.Categories.AsNoTracking().ToListAsync(cancellationToken),
            products = await dbContext.ProductItems.AsNoTracking().ToListAsync(cancellationToken),
            batches = await dbContext.ProductBatches.AsNoTracking().ToListAsync(cancellationToken),
            sales = await dbContext.Sales.AsNoTracking().Include(s => s.Items).ToListAsync(cancellationToken),
            saleReturns = await dbContext.SaleReturns.AsNoTracking().Include(r => r.Items).ToListAsync(cancellationToken),
            purchaseOrders = await dbContext.PurchaseOrders.AsNoTracking().Include(p => p.Items).ToListAsync(cancellationToken),
            purchaseReturns = await dbContext.PurchaseReturns.AsNoTracking().Include(r => r.Items).ToListAsync(cancellationToken),
            expenses = await dbContext.Expenses.AsNoTracking().ToListAsync(cancellationToken),
            dailyClosings = await dbContext.DailyClosings.AsNoTracking().ToListAsync(cancellationToken)
        };

        var json = JsonSerializer.SerializeToUtf8Bytes(snapshot, new JsonSerializerOptions { WriteIndented = true });
        var fileName = $"storesuite-backup-{tenantContext.CurrentTenant?.Slug ?? "default"}-{DateTime.UtcNow:yyyyMMdd-HHmm}.json";
        return File(json, "application/json", fileName);
    }
}
