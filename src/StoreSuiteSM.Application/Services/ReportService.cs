using StoreSuiteSM.Application.DTOs.Reports;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<StockReportItemDto>> GetStockReportAsync(int? categoryId, CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.ProductItems.GetAllWithCategoryAsync(cancellationToken);

        return products
            .Where(p => categoryId is null || p.CategoryId == categoryId)
            .OrderBy(p => p.Category.Name)
            .ThenBy(p => p.Name)
            .Select(p =>
            {
                var quantityInStock = p.Batches.Sum(b => b.QuantityRemaining);
                var stockValue = p.Batches.Sum(b => b.QuantityRemaining * b.UnitPrice);

                return new StockReportItemDto
                {
                    ProductItemId = p.Id,
                    Sku = p.Sku,
                    ProductName = p.Name,
                    CategoryName = p.Category.Name,
                    QuantityInStock = quantityInStock,
                    ReorderLevel = p.ReorderLevel,
                    AvgUnitPrice = quantityInStock > 0 ? stockValue / quantityInStock : 0,
                    StockValue = stockValue,
                    IsBelowReorderLevel = quantityInStock <= p.ReorderLevel
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<SalesReportItemDto>> GetSalesReportAsync(ReportFilterDto filter)
    {
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(filter.FromDate, filter.ToDate);
        var returnsBySale = await GetReturnsBySaleIdAsync(sales);

        return sales
            .OrderByDescending(s => s.SaleDate)
            .Select(s =>
            {
                var returns = returnsBySale.GetValueOrDefault(s.Id) ?? new List<SaleReturn>();
                return new SalesReportItemDto
                {
                    SaleId = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    SaleDate = s.SaleDate,
                    CustomerName = s.CustomerName,
                    TotalItems = s.Items.Sum(i => i.Quantity),
                    TotalAmount = s.TotalAmount,
                    DeliveryCharge = s.DeliveryCharge,
                    ReturnedAmount = returns.Sum(r => r.RefundAmount),
                    ExpenseAmount = s.Expenses.Sum(e => e.Amount),
                    PaymentStatus = s.PaymentStatus,
                    FollowUpDate = s.FollowUpDate,
                    BalanceAmount = s.BalanceAmount
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<SalesReportLineItemDto>> GetSalesReportItemsAsync(ReportFilterDto filter)
    {
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return sales
            .OrderByDescending(s => s.SaleDate)
            .SelectMany(s => s.Items.Select(i => new SalesReportLineItemDto
            {
                InvoiceNumber = s.InvoiceNumber,
                SaleDate = s.SaleDate,
                CustomerName = s.CustomerName,
                ProductItemName = !string.IsNullOrWhiteSpace(i.ItemName) ? i.ItemName : i.ProductBatch.ProductItem.Name,
                BatchNumber = i.ProductBatch.BatchNumber,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Discount = i.Discount,
                LineTotal = i.LineTotal
            }))
            .ToList();
    }

    public async Task<IReadOnlyList<PurchaseReportItemDto>> GetPurchaseReportAsync(ReportFilterDto filter)
    {
        var orders = await _unitOfWork.PurchaseOrders.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return orders
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new PurchaseReportItemDto
            {
                PurchaseOrderId = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                SupplierName = o.SupplierName,
                Status = o.Status,
                TotalItems = o.Items.Sum(i => i.Quantity),
                TotalAmount = o.TotalAmount
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PurchaseReportLineItemDto>> GetPurchaseReportItemsAsync(ReportFilterDto filter)
    {
        var orders = await _unitOfWork.PurchaseOrders.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return orders
            .OrderByDescending(o => o.OrderDate)
            .SelectMany(o => o.Items.Select(i => new PurchaseReportLineItemDto
            {
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                SupplierName = o.SupplierName,
                ProductItemName = i.ProductItem.Name,
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
                LineTotal = i.LineTotal
            }))
            .ToList();
    }

    public async Task<IReadOnlyList<ProfitLossReportItemDto>> GetProfitLossReportAsync(ReportFilterDto filter)
    {
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(filter.FromDate, filter.ToDate);
        var returnsBySale = await GetReturnsBySaleIdAsync(sales);

        return sales
            .OrderByDescending(s => s.SaleDate)
            .Select(s =>
            {
                var returns = returnsBySale.GetValueOrDefault(s.Id) ?? new List<SaleReturn>();
                var totalRefunded = returns.Sum(r => r.RefundAmount);
                var totalReturnedCost = returns.Sum(r => r.Items.Sum(i => i.Quantity * i.SaleItem.ProductBatch.CostPrice));

                return new ProfitLossReportItemDto
                {
                    SaleId = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    SaleDate = s.SaleDate,
                    // Net of returns: a refund reduces realized revenue, the returned stock's cost
                    // basis is no longer cost of goods sold - same netting as PartnerFinanceService.
                    // ComputeReturnedCostAndProfitByPartner, kept in sync so this report and
                    // Partners > Ledger always agree on profit.
                    CustomerName = s.CustomerName,
                    Revenue = s.Items.Sum(i => i.LineTotal) + s.DeliveryCharge - totalRefunded,
                    Cost = s.Items.Sum(i => i.Quantity * i.ProductBatch.CostPrice) - totalReturnedCost,
                    Expenses = s.Expenses.Sum(e => e.Amount)
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PartnerProfitShareDto>> GetPartnerProfitSharesAsync(ReportFilterDto filter)
    {
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(filter.FromDate, filter.ToDate);
        var returnsBySale = await GetReturnsBySaleIdAsync(sales);
        var allReturns = returnsBySale.Values.SelectMany(r => r).ToList();
        var (returnedCostByPartner, profitReductionByPartner) = PartnerFinanceService.ComputeReturnedCostAndProfitByPartner(allReturns);

        var amountsByPartnerId = new Dictionary<int, decimal>();
        var revenueByPartnerId = new Dictionary<int, decimal>();
        var partnerNames = new Dictionary<int, string>();
        decimal unallocated = 0;
        decimal unallocatedRevenue = 0;

        foreach (var sale in sales)
        {
            var saleGrossProfit = sale.Items.Sum(i => i.LineTotal - i.Quantity * i.ProductBatch.CostPrice);
            var saleExpense = sale.Expenses.Sum(e => e.Amount);
            var netAdjustment = sale.DeliveryCharge - saleExpense;

            // Neither a sale-linked expense nor the customer-paid delivery charge is tied to any
            // one item, so neither can be attributed to a single partner either — instead every
            // item's profit contribution to this sale is scaled by the same ratio, which comes out
            // to each partner gaining/losing a share proportional to how much gross profit they
            // contributed to this particular sale.
            var scaleFactor = saleGrossProfit == 0 ? 1m : (saleGrossProfit + netAdjustment) / saleGrossProfit;
            if (saleGrossProfit == 0 && netAdjustment != 0)
            {
                // No gross profit to prorate against on this sale - nothing to scale, so the
                // net adjustment has nowhere fair to land except the unallocated bucket.
                unallocated += netAdjustment;
            }

            foreach (var item in sale.Items)
            {
                var profit = (item.LineTotal - item.Quantity * item.ProductBatch.CostPrice) * scaleFactor;
                // Revenue isn't adjusted for delivery charge/expenses (no scaleFactor) - it's a
                // straightforward item-tied figure, unlike profit which absorbs those adjustments.
                var revenue = item.LineTotal;
                var partnerShares = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;

                if (partnerShares is null || partnerShares.Count == 0)
                {
                    unallocated += profit;
                    unallocatedRevenue += revenue;
                    continue;
                }

                foreach (var share in partnerShares)
                {
                    var amount = profit * share.SharePercentage / 100m;
                    amountsByPartnerId[share.PartnerId] = amountsByPartnerId.GetValueOrDefault(share.PartnerId) + amount;
                    revenueByPartnerId[share.PartnerId] = revenueByPartnerId.GetValueOrDefault(share.PartnerId) + revenue * share.SharePercentage / 100m;
                    partnerNames[share.PartnerId] = share.Partner.Name;
                }
            }
        }

        // Net out each partner's return-driven profit reduction - identical computation to
        // PartnerFinanceService's ledger/summary treatment (see ComputeReturnedCostAndProfitByPartner).
        foreach (var (partnerId, reduction) in profitReductionByPartner)
        {
            amountsByPartnerId[partnerId] = amountsByPartnerId.GetValueOrDefault(partnerId) - reduction;
        }

        // Net revenue the same way Total Sale Amount is netted elsewhere (PartnerFinanceService) -
        // returnedCost + returnedProfit together equal the refund share attributable to this partner.
        foreach (var partnerId in revenueByPartnerId.Keys.ToList())
        {
            var refundShare = returnedCostByPartner.GetValueOrDefault(partnerId) + profitReductionByPartner.GetValueOrDefault(partnerId);
            revenueByPartnerId[partnerId] -= refundShare;
        }

        var result = amountsByPartnerId
            .Select(kvp => new PartnerProfitShareDto
            {
                PartnerName = partnerNames.GetValueOrDefault(kvp.Key, "Unknown"),
                Amount = kvp.Value,
                RevenueAmount = revenueByPartnerId.GetValueOrDefault(kvp.Key)
            })
            .OrderByDescending(s => s.Amount)
            .ToList();

        if (unallocated != 0 || unallocatedRevenue != 0)
        {
            result.Add(new PartnerProfitShareDto { PartnerName = "Unallocated", Amount = unallocated, RevenueAmount = unallocatedRevenue });
        }

        return result;
    }

    /// <summary>Every SaleReturn tied to one of the given sales, grouped by SaleId - shared by
    /// GetProfitLossReportAsync and GetPartnerProfitSharesAsync so both net out returns from the
    /// same underlying set.</summary>
    private async Task<Dictionary<int, List<SaleReturn>>> GetReturnsBySaleIdAsync(IReadOnlyList<Sale> sales)
    {
        var saleIds = sales.Select(s => s.Id).ToHashSet();
        var returns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync();
        return returns
            .Where(r => saleIds.Contains(r.SaleId))
            .GroupBy(r => r.SaleId)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    public async Task<IReadOnlyList<SaleProfitItemDto>> GetSaleProfitBreakdownAsync(int saleId)
    {
        var sale = await _unitOfWork.Sales.GetByIdWithItemsAsync(saleId);
        if (sale is null)
        {
            return Array.Empty<SaleProfitItemDto>();
        }

        return sale.Items.Select(item =>
        {
            var revenue = item.LineTotal;
            var cost = item.Quantity * item.ProductBatch.CostPrice;
            var profit = revenue - cost;
            var purchaseOrder = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder;
            var partnerShares = purchaseOrder?.PartnerShares;

            var shareDtos = partnerShares is null || partnerShares.Count == 0
                ? new List<PartnerProfitShareDto> { new() { PartnerName = "Unallocated", Amount = profit } }
                : partnerShares
                    .Select(share => new PartnerProfitShareDto
                    {
                        PartnerName = share.Partner.Name,
                        SharePercentage = share.SharePercentage,
                        Amount = profit * share.SharePercentage / 100m
                    })
                    .ToList();

            return new SaleProfitItemDto
            {
                SaleItemId = item.Id,
                ProductItemName = !string.IsNullOrWhiteSpace(item.ItemName) ? item.ItemName : item.ProductBatch.ProductItem.Name,
                Quantity = item.Quantity,
                Revenue = revenue,
                Cost = cost,
                PurchaseOrderNumber = purchaseOrder?.OrderNumber,
                PartnerShares = shareDtos
            };
        }).ToList();
    }

    public async Task<IReadOnlyList<SaleReturnReportItemDto>> GetSaleReturnsReportAsync(ReportFilterDto filter)
    {
        var returns = await _unitOfWork.SaleReturns.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return returns
            .OrderByDescending(r => r.ReturnDate)
            .Select(r => new SaleReturnReportItemDto
            {
                SaleReturnId = r.Id,
                SaleId = r.SaleId,
                InvoiceNumber = r.Sale.InvoiceNumber,
                CustomerName = r.Sale.CustomerName,
                ReturnDate = r.ReturnDate,
                Type = r.Type,
                Reason = r.Reason,
                ItemsSummary = string.Join(", ", r.Items.Select(i => $"{i.Quantity} x {(!string.IsNullOrWhiteSpace(i.SaleItem.ItemName) ? i.SaleItem.ItemName : i.SaleItem.ProductBatch.ProductItem.Name)}")),
                TotalQuantityReturned = r.Items.Sum(i => i.Quantity),
                RefundAmount = r.RefundAmount,
                RefundMethod = r.RefundMethod,
                NewItemsTotal = r.NewItemsTotal
            })
            .ToList();
    }

    /// <summary>One product's full stock history with a running quantity balance - reconstructed
    /// from PurchaseOrderItem (batch creation), SaleItem, and SaleReturnItem, since there's no
    /// dedicated stock-movement log table (see StockLedgerEntryDto). Sale dates use the sale's own
    /// SaleDate (admin-editable, matches how PartnerFinanceService's ledger treats a Sale) - an
    /// exchange's new-item leg is just another SaleItem on the same Sale, so it's dated the same as
    /// the rest of that sale rather than its own exchange date; a deleted Sale's original stock-out
    /// movement is not reconstructable, since deleting a Sale removes the row entirely.</summary>
    public async Task<IReadOnlyList<StockLedgerEntryDto>> GetStockLedgerAsync(int productItemId)
    {
        var batches = await _unitOfWork.ProductBatches.GetByProductIdWithPurchaseOrderAsync(productItemId);
        var batchesById = batches.ToDictionary(b => b.Id);

        var sales = await _unitOfWork.Sales.GetAllWithItemsAsync();
        var returns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync();
        var corrections = await _unitOfWork.StockCorrections.GetByProductIdAsync(productItemId);

        var entries = new List<StockLedgerEntryDto>();

        foreach (var batch in batches)
        {
            entries.Add(new StockLedgerEntryDto
            {
                Date = batch.PurchaseDate,
                CreatedAt = batch.CreatedAt,
                Type = "Purchase Received",
                BatchNumber = batch.BatchNumber,
                Reference = batch.PurchaseOrderItem?.PurchaseOrder?.OrderNumber ?? "-",
                Description = $"Received into batch {batch.BatchNumber}",
                Quantity = batch.QuantityPurchased
            });
            foreach (var purchaseReturn in batch.PurchaseOrderItem!.PurchaseOrder.Returns)
            {
                foreach (var item in purchaseReturn.Items.Where(i => i.PurchaseOrderItemId == batch.PurchaseOrderItemId))
                {
                    entries.Add(new StockLedgerEntryDto
                    {
                        Date = purchaseReturn.ReturnDate, CreatedAt = purchaseReturn.CreatedAt,
                        Type = "Purchase Return", BatchNumber = batch.BatchNumber,
                        Reference = $"PR-{purchaseReturn.Id}", Description = purchaseReturn.Reason,
                        Quantity = -item.Quantity
                    });
                }
            }
        }

        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                if (!batchesById.TryGetValue(item.ProductBatchId, out var batch))
                {
                    continue;
                }

                entries.Add(new StockLedgerEntryDto
                {
                    Date = sale.SaleDate,
                    CreatedAt = sale.CreatedAt,
                    Type = "Sale",
                    BatchNumber = batch.BatchNumber,
                    Reference = sale.InvoiceNumber,
                    Description = $"Sold {item.Quantity} on {sale.InvoiceNumber}",
                    Quantity = -item.Quantity
                });
            }
        }

        foreach (var saleReturn in returns)
        {
            foreach (var returnItem in saleReturn.Items)
            {
                if (!batchesById.TryGetValue(returnItem.SaleItem.ProductBatchId, out var batch))
                {
                    continue;
                }

                var isExchange = saleReturn.Type == SaleReturnType.Exchange;
                entries.Add(new StockLedgerEntryDto
                {
                    Date = saleReturn.ReturnDate,
                    CreatedAt = saleReturn.CreatedAt,
                    Type = isExchange ? "Exchange Return" : "Return",
                    BatchNumber = batch.BatchNumber,
                    Reference = saleReturn.Sale?.InvoiceNumber ?? "-",
                    Description = $"{(isExchange ? "Exchanged" : "Returned")} {returnItem.Quantity} from {saleReturn.Sale?.InvoiceNumber}",
                    Quantity = returnItem.Quantity
                });
            }
        }

        foreach (var correction in corrections)
        {
            if (!batchesById.TryGetValue(correction.ProductBatchId, out var batch))
            {
                continue;
            }

            entries.Add(new StockLedgerEntryDto
            {
                Date = correction.CorrectionDate,
                CreatedAt = correction.CreatedAt,
                Type = "Correction",
                BatchNumber = batch.BatchNumber,
                Reference = "Manual",
                Description = correction.Reason,
                Quantity = correction.QuantityDelta
            });
        }

        // Oldest first, like PartnerFinanceService's single-partner Ledger - reads top-to-bottom as
        // the running balance accumulates. Sort by calendar day, not exact time, then CreatedAt as
        // tie-breaker - same reasoning as everywhere else in this app (plain date pickers default
        // to midnight).
        var sorted = entries.OrderBy(e => e.Date.Date).ThenBy(e => e.CreatedAt).ToList();

        var running = 0m;
        foreach (var entry in sorted)
        {
            running += entry.Quantity;
            entry.RunningQuantity = running;
        }

        return sorted;
    }

    public async Task<IReadOnlyList<PaymentReportItemDto>> GetCustomerPaymentReportAsync(ReportFilterDto filter)
    {
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return sales
            .OrderByDescending(s => s.SaleDate)
            .Select(s => new PaymentReportItemDto
            {
                PartyType = "Customer",
                ReferenceId = s.Id,
                ReferenceNumber = s.InvoiceNumber,
                Date = s.SaleDate,
                PartyName = s.CustomerName,
                TotalAmount = s.GrandTotal,
                ExpenseAmount = s.Expenses.Sum(e => e.Amount),
                PaymentReceived = s.GrandTotal - (s.BalanceAmount ?? 0),
                PaymentStatus = s.PaymentStatus.ToString(),
                BalanceAmount = s.BalanceAmount,
                PaymentMethod = FormatPaymentMethod(s.PaymentMethod),
                FollowUpDate = s.FollowUpDate
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PaymentReportItemDto>> GetSupplierPaymentReportAsync(ReportFilterDto filter)
    {
        var orders = await _unitOfWork.PurchaseOrders.GetByDateRangeAsync(filter.FromDate, filter.ToDate);

        return orders
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new PaymentReportItemDto
            {
                PartyType = "Supplier",
                ReferenceId = o.Id,
                ReferenceNumber = o.OrderNumber,
                Date = o.OrderDate,
                PartyName = o.SupplierName,
                TotalAmount = o.TotalAmount,
                ExpenseAmount = 0,
                PaymentReceived = o.TotalAmount - (o.BalanceAmount ?? 0),
                PaymentStatus = o.PaymentStatus.ToString(),
                BalanceAmount = o.BalanceAmount,
                PaymentMethod = FormatPaymentMethod(o.PaymentMethod),
                FollowUpDate = o.FollowUpDate
            })
            .ToList();
    }

    private static string FormatPaymentMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "Bank Transfer",
        PaymentMethod.Upi => "UPI",
        _ => method.ToString()
    };

    // Every transaction ever recorded is fetched once (from a fixed epoch, not filter.FromDate) so
    // the opening balance can be computed as everything before the range - a real cash book can't
    // start "empty" on an arbitrary date, or Closing Balance from one period wouldn't carry into the
    // next period's Opening Balance.
    private static readonly DateTime Epoch = new(2000, 1, 1);

    public async Task<CashFlowReportDto> GetCashFlowReportAsync(ReportFilterDto filter)
    {
        var upperBound = DateTime.UtcNow.AddYears(100);
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(Epoch, upperBound);
        var saleReturns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync();
        var orders = await _unitOfWork.PurchaseOrders.GetByDateRangeAsync(Epoch, upperBound);
        var expenses = await _unitOfWork.Expenses.GetByDateRangeAsync(Epoch, upperBound);
        var withdrawals = await _unitOfWork.PartnerWithdrawals.GetAllWithPartnerAsync();

        var all = new List<CashFlowReportItemDto>();

        foreach (var sale in sales)
        {
            var received = sale.GrandTotal - (sale.BalanceAmount ?? 0);
            if (received == 0)
            {
                continue;
            }
            all.Add(new CashFlowReportItemDto
            {
                Date = sale.SaleDate,
                Type = "Sale",
                ReferenceNumber = sale.InvoiceNumber,
                PartyName = sale.CustomerName,
                Description = $"Payment received for sale {sale.InvoiceNumber}",
                CashIn = received,
                PaymentMethod = FormatPaymentMethod(sale.PaymentMethod)
            });
        }

        foreach (var saleReturn in saleReturns)
        {
            if (saleReturn.RefundAmount <= 0)
            {
                continue;
            }
            all.Add(new CashFlowReportItemDto
            {
                Date = saleReturn.ReturnDate,
                Type = "Sale Return",
                ReferenceNumber = saleReturn.Sale.InvoiceNumber,
                PartyName = saleReturn.Sale.CustomerName,
                Description = $"Refund for return on sale {saleReturn.Sale.InvoiceNumber}",
                CashOut = saleReturn.RefundAmount,
                PaymentMethod = FormatPaymentMethod(saleReturn.RefundMethod)
            });
        }

        foreach (var order in orders)
        {
            var paid = order.TotalAmount - (order.BalanceAmount ?? 0);
            // Partner Investment/Reinvested per share - see PurchaseOrderPartner.NewAmount remarks.
            // Investment is real fresh cash a partner put into the business; Reinvested is profit
            // they already earned being redeployed here instead of withdrawn first, so it never
            // touches actual cash (shown as a memo row - zero CashIn/CashOut). Added before the
            // Purchase row below - money comes in from partners before it goes out to the supplier,
            // and OrderBy(Date) is a stable sort, so same-date rows keep this insertion order.
            foreach (var share in order.PartnerShares)
            {
                var shareAmount = order.TotalAmount * share.SharePercentage / 100m;
                var reinvested = Math.Max(0, shareAmount - share.NewAmount);
                reinvested = reinvested < 0.01m ? 0m : reinvested;

                if (share.NewAmount != 0)
                {
                    all.Add(new CashFlowReportItemDto
                    {
                        Date = order.OrderDate,
                        Type = "Partner Investment",
                        ReferenceNumber = order.OrderNumber,
                        PartyName = share.Partner.Name,
                        Description = $"{share.Partner.Name} funded {share.SharePercentage:0.##}% of purchase order {order.OrderNumber}",
                        CashIn = share.NewAmount,
                        PaymentMethod = FormatPaymentMethod(share.PaymentMethod)
                    });
                }

                if (reinvested != 0)
                {
                    all.Add(new CashFlowReportItemDto
                    {
                        Date = order.OrderDate,
                        Type = "Reinvested",
                        ReferenceNumber = order.OrderNumber,
                        PartyName = share.Partner.Name,
                        Description = $"{share.Partner.Name} reinvested {reinvested:C} of earlier profit into purchase order {order.OrderNumber} — no cash movement",
                        PaymentMethod = "Journal",
                        IsMemo = true
                    });
                }
            }

            if (paid != 0)
            {
                all.Add(new CashFlowReportItemDto
                {
                    Date = order.OrderDate,
                    Type = "Purchase",
                    ReferenceNumber = order.OrderNumber,
                    PartyName = order.SupplierName,
                    Description = $"Payment made for purchase order {order.OrderNumber}",
                    CashOut = paid,
                    PaymentMethod = FormatPaymentMethod(order.PaymentMethod)
                });
            }
        }

        foreach (var expense in expenses)
        {
            all.Add(new CashFlowReportItemDto
            {
                Date = expense.ExpenseDate,
                Type = "Expense",
                ReferenceNumber = string.Empty,
                PartyName = expense.Category.Name,
                Description = expense.Description,
                CashOut = expense.Amount,
                PaymentMethod = FormatPaymentMethod(expense.PaymentMethod)
            });
        }

        foreach (var withdrawal in withdrawals)
        {
            var isSettlementPayout = withdrawal.Source == PartnerWithdrawalSource.SettlementPayout;
            all.Add(new CashFlowReportItemDto
            {
                Date = withdrawal.WithdrawalDate,
                Type = isSettlementPayout ? "Settlement Payout" : "Withdrawal",
                ReferenceNumber = string.Empty,
                PartyName = withdrawal.Partner.Name,
                Description = isSettlementPayout
                    ? $"{(withdrawal.Note ?? "Settlement payout")} ({withdrawal.Amount:C} — already counted in Expenses)"
                    : (withdrawal.Note ?? "Partner withdrawal"),
                CashOut = isSettlementPayout ? 0m : withdrawal.Amount,
                PaymentMethod = isSettlementPayout ? "Journal" : FormatPaymentMethod(withdrawal.PaymentMethod),
                IsMemo = isSettlementPayout
            });
        }

        var sorted = all.OrderBy(e => e.Date).ToList();

        var openingBalance = sorted
            .Where(e => e.Date < filter.FromDate.Date && !e.IsMemo)
            .Sum(e => e.CashIn - e.CashOut);

        var items = sorted
            .Where(e => e.Date >= filter.FromDate.Date && e.Date < filter.ToDate.Date.AddDays(1))
            .ToList();

        var closingBalance = openingBalance + items.Where(e => !e.IsMemo).Sum(e => e.CashIn - e.CashOut);

        return new CashFlowReportDto
        {
            OpeningBalance = openingBalance,
            ClosingBalance = closingBalance,
            Items = items
        };
    }

    public async Task<IReadOnlyList<PartnerWithdrawalReportItemDto>> GetPartnerWithdrawalReportAsync(ReportFilterDto filter)
    {
        var from = filter.FromDate.Date;
        var toExclusive = filter.ToDate.Date.AddDays(1);
        var withdrawals = await _unitOfWork.PartnerWithdrawals.GetAllWithPartnerAsync();

        return withdrawals
            .Where(w => w.Source == PartnerWithdrawalSource.Direct
                && w.WithdrawalDate >= from
                && w.WithdrawalDate < toExclusive)
            .OrderByDescending(w => w.WithdrawalDate)
            .ThenByDescending(w => w.Id)
            .Select(w => new PartnerWithdrawalReportItemDto
            {
                WithdrawalId = w.Id,
                WithdrawalDate = w.WithdrawalDate,
                PartnerId = w.PartnerId,
                PartnerName = w.Partner.Name,
                Amount = w.Amount,
                PaymentMethod = FormatPaymentMethod(w.PaymentMethod),
                Note = w.Note
            })
            .ToList();
    }
}
