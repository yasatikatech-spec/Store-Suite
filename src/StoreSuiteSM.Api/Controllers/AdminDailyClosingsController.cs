using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/daily-closings")]
public sealed class AdminDailyClosingsController(
    ApplicationDbContext dbContext,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetSummary(DateTime? date = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        var targetDate = (date ?? DateTime.UtcNow).Date;
        var expectedCash = await ComputeExpectedCashAsync(dbContext, targetDate);
        var history = await dbContext.DailyClosings
            .AsNoTracking()
            .OrderByDescending(c => c.ClosingDate)
            .ThenByDescending(c => c.Id)
            .Take(30)
            .ToListAsync();

        return Ok(new
        {
            date = targetDate.ToString("yyyy-MM-dd"),
            expectedCash,
            history
        });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<DailyClosing>> CloseDay(CloseDayRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        if (request.CountedCash < 0m)
        {
            return Problem(statusCode: 400, title: "Invalid amount", detail: "Counted cash cannot be negative.");
        }

        var targetDate = (request.ClosingDate ?? DateTime.UtcNow).Date;
        var utcDate = DateTime.SpecifyKind(targetDate, DateTimeKind.Utc);
        var expectedCash = await ComputeExpectedCashAsync(dbContext, targetDate);
        var difference = request.CountedCash - expectedCash;

        var closing = new DailyClosing
        {
            ClosingDate = utcDate,
            ExpectedCash = expectedCash,
            CountedCash = request.CountedCash,
            Difference = difference,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            ClosedByUsername = User.Identity?.Name ?? "admin"
        };

        dbContext.DailyClosings.Add(closing);
        await dbContext.SaveChangesAsync();
        return Ok(closing);
    }

    public static async Task<decimal> ComputeExpectedCashAsync(ApplicationDbContext db, DateTime date)
    {
        var dayStart = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        var dayEnd = dayStart.AddDays(1);

        var sales = await db.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.SaleDate >= dayStart && s.SaleDate < dayEnd && s.PaymentMethod == PaymentMethod.Cash)
            .ToListAsync();

        decimal cashIn = 0m;
        foreach (var sale in sales)
        {
            var credit = sale.PaymentStatus switch
            {
                PaymentStatus.Credit => sale.BalanceAmount ?? sale.GrandTotal,
                PaymentStatus.Partial => Math.Min(sale.GrandTotal, sale.BalanceAmount ?? 0m),
                _ => 0m
            };
            cashIn += Math.Max(0m, sale.GrandTotal - credit);
        }

        var cashExpenses = await db.Expenses
            .AsNoTracking()
            .Where(e => e.ExpenseDate >= dayStart && e.ExpenseDate < dayEnd && e.PaymentMethod == PaymentMethod.Cash)
            .SumAsync(e => e.Amount);

        var cashRefunds = await db.SaleReturns
            .AsNoTracking()
            .Where(r => r.ReturnDate >= dayStart && r.ReturnDate < dayEnd && r.RefundMethod == PaymentMethod.Cash)
            .SumAsync(r => r.RefundAmount);

        return cashIn - cashExpenses - cashRefunds;
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Sales);

    public sealed record CloseDayRequest(DateTime? ClosingDate, decimal CountedCash, string? Notes);
}
