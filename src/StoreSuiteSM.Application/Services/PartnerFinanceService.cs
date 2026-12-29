using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class PartnerFinanceService : IPartnerFinanceService
{
    private readonly IUnitOfWork _unitOfWork;

    public PartnerFinanceService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PartnerFinancialSummaryDto>> GetAllSummariesAsync(CancellationToken cancellationToken = default)
    {
        var partners = await _unitOfWork.Partners.GetAllAsync(cancellationToken);
        var purchaseOrders = await _unitOfWork.PurchaseOrders.GetAllWithItemsAsync(cancellationToken);
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue, cancellationToken);
        var returns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync(cancellationToken);
        var withdrawals = await _unitOfWork.PartnerWithdrawals.GetAllWithPartnerAsync(cancellationToken);
        var expenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync(cancellationToken);

        var totalShareCommitment = ComputeInvestedByPartner(purchaseOrders);
        var saleAmount = ComputeSaleAmountByPartner(sales);
        var grossProfit = ComputeProfitByPartner(sales);
        var grossCostRecovered = ComputeCostRecoveredByPartner(sales);
        var (returnedCost, returnedProfit) = ComputeReturnedCostAndProfitByPartner(returns);
        var reinvested = ComputeReinvestedByPartner(purchaseOrders);
        var withdrawn = withdrawals.GroupBy(w => w.PartnerId).ToDictionary(g => g.Key, g => g.Sum(w => w.Amount));
        var withdrawnSettlement = withdrawals.Where(w => w.Source == PartnerWithdrawalSource.SettlementPayout)
            .GroupBy(w => w.PartnerId).ToDictionary(g => g.Key, g => g.Sum(w => w.Amount));
        var settlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync(cancellationToken);
        var settlementReceived = settlements.Where(s => s.Source == PartnerSettlementSource.Investment)
            .GroupBy(s => s.OwedToPartnerId).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount));

        var partnerIds = partners.Select(p => p.Id).ToList();
        // Net of returns - a returned item's stock physically comes back (out of cost-recovered,
        // back into Invested in Stock) and its refunded profit portion comes back out of what the
        // partner actually earned. See ComputeReturnedCostAndProfitByPartner.
        var costRecovered = partnerIds.ToDictionary(id => id, id => grossCostRecovered.GetValueOrDefault(id) - returnedCost.GetValueOrDefault(id));
        var rawProfit = partnerIds.ToDictionary(id => id, id => grossProfit.GetValueOrDefault(id) - returnedProfit.GetValueOrDefault(id));
        // Sale Amount = Sale Cost Recovered + Profit always (LineTotal = cost + profit, per line) -
        // netting it by the same refundShare (returnedCost + returnedProfit) as the other two keeps
        // that identity true even after a return.
        var netSaleAmount = partnerIds.ToDictionary(id => id,
            id => saleAmount.GetValueOrDefault(id) - returnedCost.GetValueOrDefault(id) - returnedProfit.GetValueOrDefault(id));

        // Expense-share ratios use profit net of returns (a partner's fair slice of general
        // business expenses should reflect what they actually ended up earning) but NOT
        // reinvestment (an unrelated capital-structure choice) - see ComputeReinvestedByPartner.
        var expenseShare = ComputeExpenseShareByPartner(partnerIds, rawProfit, expenses, sales);

        return partners
            .Select(p => BuildSummary(p.Id, p.Name, totalShareCommitment, netSaleAmount, rawProfit, costRecovered, expenseShare, withdrawn, withdrawnSettlement, settlementReceived, reinvested))
            .OrderByDescending(s => s.Balance)
            .ToList();
    }

    public async Task<PartnerFinancialDetailDto?> GetDetailAsync(int partnerId)
    {
        var partner = await _unitOfWork.Partners.GetByIdAsync(partnerId);
        if (partner is null)
        {
            return null;
        }

        var allPartners = await _unitOfWork.Partners.GetAllAsync();
        var purchaseOrders = await _unitOfWork.PurchaseOrders.GetAllWithItemsAsync();
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue);
        var returns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync();
        var withdrawals = await _unitOfWork.PartnerWithdrawals.GetByPartnerIdAsync(partnerId);
        var allExpenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync();

        var allPartnerIds = allPartners.Select(p => p.Id).ToList();
        var (returnedCostByPartner, returnedProfitByPartner) = ComputeReturnedCostAndProfitByPartner(returns);
        var returnedCost = returnedCostByPartner.GetValueOrDefault(partnerId);
        var returnedProfit = returnedProfitByPartner.GetValueOrDefault(partnerId);

        var totalShareCommitment = ComputeInvestedByPartner(purchaseOrders).GetValueOrDefault(partnerId);
        // Net of returns (Sale Cost Recovered + Profit below) - see the note on the same netting
        // in GetAllSummariesAsync.
        var saleAmount = ComputeSaleAmountByPartner(sales).GetValueOrDefault(partnerId) - returnedCost - returnedProfit;
        var profitByMonth = ComputeMonthlyProfitForPartner(sales, partnerId);
        var rawProfit = profitByMonth.Sum(m => m.Value) - returnedProfit;
        var costRecoveredLifetime = ComputeCostRecoveredByPartner(sales).GetValueOrDefault(partnerId) - returnedCost;
        var reinvestedTotal = ComputeReinvestedByPartner(purchaseOrders).GetValueOrDefault(partnerId);
        var withdrawn = withdrawals.Sum(w => w.Amount);
        var withdrawnSettlement = withdrawals.Where(w => w.Source == PartnerWithdrawalSource.SettlementPayout).Sum(w => w.Amount);
        var settlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync();
        var settlementReceived = settlements.Where(s => s.OwedToPartnerId == partnerId && s.Source == PartnerSettlementSource.Investment).Sum(s => s.Amount);

        // Net of returns (not reinvestment) - used for expense-share ratio weighting, see the note
        // on the same netting in GetAllSummariesAsync.
        var grossProfitByPartner = ComputeProfitByPartner(sales);
        var profitByPartner = allPartnerIds.ToDictionary(id => id, id => grossProfitByPartner.GetValueOrDefault(id) - returnedProfitByPartner.GetValueOrDefault(id));
        var expenseShare = allExpenses.Sum(e => ComputeExpensePartnerShare(e, partnerId, allPartnerIds, profitByPartner, sales));

        // A Settlement Payout withdrawal (withdrawnSettlement) is the cash realization of an
        // obligation ExpenseShare already deducted (see GetOwedSettlementsAsync, which computes the
        // owed amount from this same ComputeExpensePartnerShare) - subtracting it again here would
        // double-charge the settling partner for the same rupee. Only a Direct withdrawal is a new,
        // additional draw against Cash in Hand.
        var totalCashOut = reinvestedTotal + expenseShare + (withdrawn - withdrawnSettlement);
        var (postCashOutSaleCost, postCashOutProfit) = ApplyCashInHandSpillover(costRecoveredLifetime, rawProfit, totalCashOut);
        var investedInStock = totalShareCommitment - costRecoveredLifetime;
        var availableToWithdraw = postCashOutSaleCost + postCashOutProfit;

        var ledger = BuildLedgerEntries(partnerId, purchaseOrders, allExpenses, sales, returns, withdrawals, settlements, allPartnerIds, profitByPartner);

        return new PartnerFinancialDetailDto
        {
            PartnerId = partner.Id,
            PartnerName = partner.Name,
            Invested = investedInStock,
            // Lifetime, unreduced - see BuildSummary's note on the same field.
            SaleCostRecovered = costRecoveredLifetime,
            TotalSaleAmount = saleAmount,
            ProfitEarned = rawProfit,
            ExpenseShare = expenseShare,
            Reinvested = reinvestedTotal,
            Withdrawn = withdrawn,
            WithdrawnSettlement = withdrawnSettlement,
            SettlementReceived = settlementReceived,
            // Total stake in the business: see the note on BuildSummary's Balance.
            Balance = investedInStock + availableToWithdraw,
            AvailableToWithdraw = availableToWithdraw,
            // Sort by calendar day, not exact time - a Purchase Order/Withdrawal/Expense date
            // comes from a plain date picker (defaults to midnight), while CreatedAt always has
            // real precision, so CreatedAt is what actually distinguishes same-day entries.
            Ledger = ledger.OrderByDescending(l => l.Date.Date).ThenByDescending(l => l.CreatedAt).ToList(),
            ProfitTrend = profitByMonth
                .OrderBy(p => p.Date)
                .Select(p => new MonthlyPointDto { Label = p.Date.ToString("MMM yyyy"), Value = p.Value })
                .ToList()
        };
    }

    public async Task<IReadOnlyList<PartnerLedgerEntryDto>> GetAllLedgerEntriesAsync()
    {
        var partners = await _unitOfWork.Partners.GetAllAsync();
        var purchaseOrders = await _unitOfWork.PurchaseOrders.GetAllWithItemsAsync();
        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue);
        var returns = await _unitOfWork.SaleReturns.GetAllWithDetailsAsync();
        var allWithdrawals = await _unitOfWork.PartnerWithdrawals.GetAllWithPartnerAsync();
        var allExpenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync();
        var allSettlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync();

        var profitByPartner = ComputeProfitByPartner(sales);
        var allPartnerIds = partners.Select(p => p.Id).ToList();

        var combined = new List<PartnerLedgerEntryDto>();
        foreach (var partner in partners)
        {
            var withdrawals = allWithdrawals.Where(w => w.PartnerId == partner.Id).ToList();
            var entries = BuildLedgerEntries(partner.Id, purchaseOrders, allExpenses, sales, returns, withdrawals, allSettlements, allPartnerIds, profitByPartner);

            foreach (var entry in entries)
            {
                entry.PartnerId = partner.Id;
                entry.PartnerName = partner.Name;
            }

            combined.AddRange(entries);
        }

        return combined.OrderByDescending(e => e.Date.Date).ThenByDescending(e => e.CreatedAt).ToList();
    }

    /// <summary>Every ledger-worthy transaction for one partner (Investment/Reinvested from their
    /// purchase order shares, one row per Sale they had a stake in, Expense Share, Delivery Charge
    /// Share, Withdrawal). Shared by GetDetailAsync (one partner) and GetAllLedgerEntriesAsync
    /// (every partner, combined) so the two views can never drift out of sync with each other.</summary>
    private static List<PartnerLedgerEntryDto> BuildLedgerEntries(
        int partnerId,
        IReadOnlyList<PurchaseOrder> purchaseOrders,
        IReadOnlyList<Expense> allExpenses,
        IReadOnlyList<Sale> sales,
        IReadOnlyList<SaleReturn> returns,
        IReadOnlyList<PartnerWithdrawal> withdrawals,
        IReadOnlyList<PartnerSettlement> settlements,
        IReadOnlyList<int> allPartnerIds,
        Dictionary<int, decimal> profitByPartner)
    {
        var ledger = new List<PartnerLedgerEntryDto>();

        foreach (var order in purchaseOrders)
        {
            var share = order.PartnerShares.FirstOrDefault(s => s.PartnerId == partnerId);
            if (share is null)
            {
                continue;
            }

            var shareAmount = order.TotalAmount * share.SharePercentage / 100m;
            var reinvested = ComputeReinvestedAmount(shareAmount, share.NewAmount);

            if (share.NewAmount != 0)
            {
                ledger.Add(new PartnerLedgerEntryDto
                {
                    Date = order.OrderDate,
                    CreatedAt = order.CreatedAt,
                    Type = "Investment",
                    Description = $"Funded {share.SharePercentage:0.##}% of purchase order {order.OrderNumber}",
                    Amount = share.NewAmount,
                    PaymentMethod = FormatPaymentMethod(share.PaymentMethod)
                });
            }

            if (reinvested != 0)
            {
                // Drawn from Cash in Hand (Sale Cost recovered + Profit combined) into Invested in
                // Stock - the running Ledger balance treats this the same as a Sale's cost/profit
                // split moving the other way, see PartnersController.Ledger.
                ledger.Add(new PartnerLedgerEntryDto
                {
                    Date = order.OrderDate,
                    CreatedAt = order.CreatedAt,
                    Type = "Reinvested",
                    Description = $"Reinvested {reinvested:C} from Cash in Hand into purchase order {order.OrderNumber} — now counted as Invested in Stock",
                    Amount = reinvested,
                    PaymentMethod = "Journal"
                });
            }
        }

        // One row per sale this partner had stock in, rather than a monthly bucket - matches how
        // stock actually moves: each sale recovers this partner's cost share (back into Invested in
        // Stock -> Cash in Hand) and recognizes their profit share, both in the same transaction.
        foreach (var sale in sales)
        {
            var (_, profitBySalePartner, costBySalePartner) = ComputeSaleProfitByPartner(sale);
            var profitShare = profitBySalePartner.GetValueOrDefault(partnerId);
            var costShare = costBySalePartner.GetValueOrDefault(partnerId);
            if (profitShare == 0 && costShare == 0)
            {
                continue;
            }

            ledger.Add(new PartnerLedgerEntryDto
            {
                Date = sale.SaleDate,
                CreatedAt = sale.CreatedAt,
                Type = "Sale",
                Description = $"Sale {sale.InvoiceNumber} — {costShare:C} cost recovered + {profitShare:C} profit",
                Amount = costShare + profitShare,
                CostRecoveredAmount = costShare,
                PaymentMethod = "Journal"
            });
        }

        // Mirrors the Sale loop in reverse: negative Amount/CostRecoveredAmount, so the SAME
        // running-total switch case in PartnersController.Ledger (shared with "Sale") correctly
        // moves cost back into Invested in Stock and reverses the recognized profit, with no new
        // arithmetic needed there.
        foreach (var saleReturn in returns)
        {
            var (costByReturnPartner, profitReductionByReturnPartner) = ComputeReturnedCostAndProfitByPartner(new[] { saleReturn });
            var costShare = costByReturnPartner.GetValueOrDefault(partnerId);
            var profitReduction = profitReductionByReturnPartner.GetValueOrDefault(partnerId);
            if (costShare == 0 && profitReduction == 0)
            {
                continue;
            }

            ledger.Add(new PartnerLedgerEntryDto
            {
                Date = saleReturn.ReturnDate,
                CreatedAt = saleReturn.CreatedAt,
                Type = "Sale Return",
                Description = $"Return on sale {saleReturn.Sale.InvoiceNumber} — {costShare:C} cost restored, {profitReduction:C} profit reversed",
                Amount = -(costShare + profitReduction),
                CostRecoveredAmount = -costShare,
                PaymentMethod = "Journal"
            });
        }

        foreach (var expense in allExpenses)
        {
            var share = ComputeExpensePartnerShare(expense, partnerId, allPartnerIds, profitByPartner, sales);
            if (share == 0)
            {
                continue;
            }

            var paidByNote = expense.PaidByPartnerId == partnerId
                ? " (you paid this)"
                : expense.PaidByPartner is not null
                    ? $" (paid by {expense.PaidByPartner.Name})"
                    : string.Empty;

            // A sale-linked expense is prorated by this partner's share of that specific sale's
            // profit (matching Reports > Profit & Loss), not the flat overall-profit ratio used
            // for general business expenses — the description makes that basis explicit so the
            // number here doesn't look arbitrary next to other Expense Share lines.
            var basisNote = expense.SaleId is not null
                ? $" — this sale's expense, prorated by your share of its profit"
                : string.Empty;

            ledger.Add(new PartnerLedgerEntryDto
            {
                Date = expense.ExpenseDate,
                CreatedAt = expense.CreatedAt,
                Type = "Expense Share",
                Description = $"Share of store expense - {expense.Category.Name}: {expense.Description}{paidByNote}{basisNote}",
                Amount = -share,
                PaymentMethod = FormatPaymentMethod(expense.PaymentMethod)
            });
        }

        foreach (var withdrawal in withdrawals)
        {
            // Distinguishes real cash the partner took out from a withdrawal auto-created to fund
            // a debt settlement (see RecordSettlementAsync) - both draw down Cash in Hand the same
            // way, but only one is money the partner personally pocketed.
            var isSettlementPayout = withdrawal.Source == PartnerWithdrawalSource.SettlementPayout;
            ledger.Add(new PartnerLedgerEntryDto
            {
                Date = withdrawal.WithdrawalDate,
                CreatedAt = withdrawal.CreatedAt,
                Type = isSettlementPayout ? "Settlement Payout" : "Withdrawal",
                Description = withdrawal.Note ?? (isSettlementPayout ? "Settlement Payout" : "Withdrawal"),
                Remarks = withdrawal.Note,
                Amount = -withdrawal.Amount,
                WithdrawalId = withdrawal.Id,
                PaymentMethod = FormatPaymentMethod(withdrawal.PaymentMethod)
            });
        }

        // Informational only - shown so a partner can see they were reimbursed, but this money was
        // already theirs (they fronted the expense personally), so it doesn't add to Balance/
        // AvailableToWithdraw. See PartnerFinancialSummaryDto.SettlementReceived.
        foreach (var settlement in settlements.Where(s => s.OwedToPartnerId == partnerId && s.Source == PartnerSettlementSource.Investment))
        {
            ledger.Add(new PartnerLedgerEntryDto
            {
                Date = settlement.SettledDate,
                CreatedAt = settlement.CreatedAt,
                Type = "Settlement Received",
                Description = $"{settlement.OwedByPartner.Name} settled {settlement.Amount:C} owed to you" + (string.IsNullOrWhiteSpace(settlement.Note) ? "" : $" — {settlement.Note}"),
                Remarks = settlement.Note,
                Amount = settlement.Amount,
                PaymentMethod = "Journal",
                IsInformational = true
            });
        }

        return ledger;
    }

    private static string FormatPaymentMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "Bank Transfer",
        PaymentMethod.Upi => "UPI",
        _ => method.ToString()
    };

    public async Task<ServiceResult> RecordWithdrawalAsync(CreatePartnerWithdrawalDto dto)
    {
        if (dto.Amount <= 0)
        {
            return ServiceResult.Failure("Withdrawal amount must be greater than 0.");
        }

        var partner = await _unitOfWork.Partners.GetByIdAsync(dto.PartnerId);
        if (partner is null)
        {
            return ServiceResult.Failure("Partner not found.");
        }

        var availableCashInHand = await GetAvailableCashInHandAsync(dto.PartnerId);
        if (dto.Amount > availableCashInHand + 0.01m)
        {
            return ServiceResult.Failure(
                $"Withdrawal amount ({dto.Amount:C}) exceeds {partner.Name}'s available Cash in Hand ({availableCashInHand:C}). " +
                "Cash in Hand is Sale Cost Recovered + Profit, not counting capital still tied up as unsold stock.");
        }

        await _unitOfWork.PartnerWithdrawals.AddAsync(new PartnerWithdrawal
        {
            PartnerId = dto.PartnerId,
            Amount = dto.Amount,
            WithdrawalDate = dto.WithdrawalDate,
            Note = dto.Note,
            PaymentMethod = dto.PaymentMethod
        });
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    /// <summary>A partner's current Sale Cost Recovered + Profit (Cash in Hand) - the ceiling for
    /// how much they can withdraw, or draw on when reinvesting into a new purchase order. Mirrors
    /// the calc in GetDetailAsync/BuildSummary but only returns the number needed to validate a
    /// withdrawal/reinvestment, without building the full detail DTO/ledger.</summary>
    public async Task<decimal> GetAvailableCashInHandAsync(int partnerId)
    {
        // Delegates to the same summary calc that drives the "Available to Withdraw" column
        // (PartnerFinancialSummaryDto.AvailableToWithdraw, set in BuildSummary) rather than
        // re-deriving it independently - one code path, so the displayed figure and the enforced
        // cap can never drift out of sync.
        var summaries = await GetAllSummariesAsync();
        return summaries.FirstOrDefault(s => s.PartnerId == partnerId)?.AvailableToWithdraw ?? 0m;
    }

    public async Task<ServiceResult> DeleteWithdrawalAsync(int id)
    {
        var withdrawal = await _unitOfWork.PartnerWithdrawals.GetByIdAsync(id);
        if (withdrawal is null)
        {
            return ServiceResult.Failure("Withdrawal not found.");
        }

        _unitOfWork.PartnerWithdrawals.Remove(withdrawal);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<PartnerSettlementDto>> GetOwedSettlementsAsync()
    {
        var partners = await _unitOfWork.Partners.GetAllAsync();
        var partnerNames = partners.ToDictionary(p => p.Id, p => p.Name);
        var partnerIds = partners.Select(p => p.Id).ToList();

        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue);
        var profitByPartner = ComputeProfitByPartner(sales);

        var expenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync();
        var settlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync();

        // gross[(ower, payer)] = how much "ower" owes "payer" from expenses "payer" fronted personally.
        var gross = new Dictionary<(int Ower, int Payer), decimal>();
        foreach (var expense in expenses)
        {
            if (!expense.PaidByPartnerId.HasValue)
            {
                continue;
            }

            var payerId = expense.PaidByPartnerId.Value;
            foreach (var partnerId in partnerIds)
            {
                if (partnerId == payerId)
                {
                    continue;
                }

                var share = ComputeExpensePartnerShare(expense, partnerId, partnerIds, profitByPartner, sales);
                if (share == 0)
                {
                    continue;
                }

                var key = (partnerId, payerId);
                gross[key] = gross.GetValueOrDefault(key) + share;
            }
        }

        foreach (var settlement in settlements)
        {
            var key = (settlement.OwedByPartnerId, settlement.OwedToPartnerId);
            gross[key] = gross.GetValueOrDefault(key) - settlement.Amount;
        }

        // Net any pair that owes in both directions (e.g. both partners have personally paid
        // different expenses) down to a single net amount owed in one direction.
        var processedPairs = new HashSet<(int, int)>();
        var result = new List<PartnerSettlementDto>();

        foreach (var (ower, payer) in gross.Keys)
        {
            if (processedPairs.Contains((ower, payer)) || processedPairs.Contains((payer, ower)))
            {
                continue;
            }

            processedPairs.Add((ower, payer));
            processedPairs.Add((payer, ower));

            var net = Math.Round(gross.GetValueOrDefault((ower, payer)) - gross.GetValueOrDefault((payer, ower)), 2);

            if (net > 0.01m)
            {
                result.Add(new PartnerSettlementDto
                {
                    OwedByPartnerId = ower,
                    OwedByPartnerName = partnerNames.GetValueOrDefault(ower, "?"),
                    OwedToPartnerId = payer,
                    OwedToPartnerName = partnerNames.GetValueOrDefault(payer, "?"),
                    Amount = net
                });
            }
            else if (net < -0.01m)
            {
                result.Add(new PartnerSettlementDto
                {
                    OwedByPartnerId = payer,
                    OwedByPartnerName = partnerNames.GetValueOrDefault(payer, "?"),
                    OwedToPartnerId = ower,
                    OwedToPartnerName = partnerNames.GetValueOrDefault(ower, "?"),
                    Amount = -net
                });
            }
        }

        return result.OrderByDescending(r => r.Amount).ToList();
    }

    /// <summary>Every expense someone paid for personally, broken down per partner - the payer's own
    /// role in each transaction, which GetOwedSettlementsAsync (ower-centric) never surfaces on its
    /// own. See ExpensePaidByPartnerDto.</summary>
    public async Task<IReadOnlyList<ExpensePaidByPartnerDto>> GetExpensesPaidByPartnersAsync()
    {
        var partners = await _unitOfWork.Partners.GetAllAsync();
        var partnerNames = partners.ToDictionary(p => p.Id, p => p.Name);
        var partnerIds = partners.Select(p => p.Id).ToList();

        var sales = await _unitOfWork.Sales.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue);
        var profitByPartner = ComputeProfitByPartner(sales);

        var expenses = await _unitOfWork.Expenses.GetAllWithPartnerAsync();
        var settlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync();
        var settledExpenseOwers = settlements
            .Where(s => s.ExpenseId.HasValue)
            .Select(s => (ExpenseId: s.ExpenseId!.Value, s.OwedByPartnerId))
            .ToHashSet();

        var result = new List<ExpensePaidByPartnerDto>();
        foreach (var expense in expenses.Where(e => e.PaidByPartnerId.HasValue || !e.SaleId.HasValue || e.IsSettled).OrderByDescending(e => e.ExpenseDate))
        {
            var isWalletExpense = !expense.PaidByPartnerId.HasValue;
            var payerId = expense.PaidByPartnerId ?? 0;
            var dto = new ExpensePaidByPartnerDto
            {
                ExpenseId = expense.Id,
                Description = expense.Description,
                CategoryName = expense.Category?.Name ?? string.Empty,
                ExpenseDate = expense.ExpenseDate,
                Amount = expense.Amount,
                PaidByPartnerId = payerId,
                PaidByPartnerName = isWalletExpense ? "Yasatika Cash Wallet" : partnerNames.GetValueOrDefault(payerId, "?"),
                // Rounded to cents here (display/settlement-prefill only) rather than in
                // ComputeExpensePartnerShare itself, which other callers sum across many expenses
                // for Balance/Invested - rounding there would shift those figures by fractions of a cent.
                PayerOwnShare = isWalletExpense ? 0m : Math.Round(ComputeExpensePartnerShare(expense, payerId, partnerIds, profitByPartner, sales), 2)
            };

            foreach (var partnerId in partnerIds)
            {
                if (!isWalletExpense && partnerId == payerId)
                {
                    continue;
                }

                var share = ComputeExpensePartnerShare(expense, partnerId, partnerIds, profitByPartner, sales);
                if (share == 0)
                {
                    continue;
                }

                dto.OwerShares.Add(new ExpenseOwerShareDto
                {
                    PartnerId = partnerId,
                    PartnerName = partnerNames.GetValueOrDefault(partnerId, "?"),
                    ShareAmount = Math.Round(share, 2),
                    IsSettled = isWalletExpense || settledExpenseOwers.Contains((expense.Id, partnerId))
                });
            }

            result.Add(dto);
        }

        return result;
    }

    public async Task<IReadOnlyList<PartnerSettlementHistoryDto>> GetSettlementHistoryAsync()
    {
        var settlements = await _unitOfWork.PartnerSettlements.GetAllWithPartnersAsync();
        return settlements.Select(s => new PartnerSettlementHistoryDto
        {
            Id = s.Id,
            OwedByPartnerName = s.OwedByPartner.Name,
            OwedToPartnerName = s.OwedToPartner.Name,
            Amount = s.Amount,
            SettledDate = s.SettledDate,
            Note = s.Note,
            Source = s.Source
        }).ToList();
    }

    public async Task<ServiceResult> RecordSettlementAsync(RecordPartnerSettlementDto dto)
    {
        if (dto.Amount <= 0)
        {
            return ServiceResult.Failure("Amount must be greater than 0.");
        }

        if (dto.OwedByPartnerId == dto.OwedToPartnerId)
        {
            return ServiceResult.Failure("Select two different partners.");
        }

        var owedBy = await _unitOfWork.Partners.GetByIdAsync(dto.OwedByPartnerId);
        var owedTo = await _unitOfWork.Partners.GetByIdAsync(dto.OwedToPartnerId);
        if (owedBy is null || owedTo is null)
        {
            return ServiceResult.Failure("Partner not found.");
        }

        // "Investment" means the ower funded the payoff from the business rather than their own
        // pocket — so it needs a real withdrawal on their side, exactly as if they'd used
        // "Record Withdrawal" and then handed that cash to whoever they owed. Same available-cash
        // guard as a direct withdrawal - this is the other code path that can create one.
        if (dto.Source == PartnerSettlementSource.Investment)
        {
            var availableCashInHand = await GetAvailableCashInHandAsync(dto.OwedByPartnerId);
            if (dto.Amount > availableCashInHand + 0.01m)
            {
                return ServiceResult.Failure(
                    $"Settlement amount ({dto.Amount:C}) exceeds {owedBy.Name}'s available Cash in Hand ({availableCashInHand:C}) to fund from the business.");
            }
        }

        await _unitOfWork.PartnerSettlements.AddAsync(new PartnerSettlement
        {
            OwedByPartnerId = dto.OwedByPartnerId,
            OwedToPartnerId = dto.OwedToPartnerId,
            Amount = dto.Amount,
            SettledDate = dto.SettledDate,
            Note = dto.Note,
            Source = dto.Source,
            ExpenseId = dto.ExpenseId
        });

        if (dto.Source == PartnerSettlementSource.Investment)
        {
            await _unitOfWork.PartnerWithdrawals.AddAsync(new PartnerWithdrawal
            {
                PartnerId = dto.OwedByPartnerId,
                Amount = dto.Amount,
                WithdrawalDate = dto.SettledDate,
                Note = $"Settlement paid to {owedTo.Name}" + (string.IsNullOrWhiteSpace(dto.Note) ? "" : $" — {dto.Note}"),
                Source = PartnerWithdrawalSource.SettlementPayout
            });
        }

        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteSettlementAsync(int id)
    {
        var settlement = await _unitOfWork.PartnerSettlements.GetByIdAsync(id);
        if (settlement is null)
        {
            return ServiceResult.Failure("Settlement not found.");
        }

        _unitOfWork.PartnerSettlements.Remove(settlement);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private static PartnerFinancialSummaryDto BuildSummary(
        int partnerId,
        string partnerName,
        Dictionary<int, decimal> totalShareCommitment,
        Dictionary<int, decimal> saleAmount,
        Dictionary<int, decimal> rawProfit,
        Dictionary<int, decimal> costRecovered,
        Dictionary<int, decimal> expenseShare,
        Dictionary<int, decimal> withdrawn,
        Dictionary<int, decimal> withdrawnSettlement,
        Dictionary<int, decimal> settlementReceived,
        Dictionary<int, decimal> reinvested)
    {
        var commitment = totalShareCommitment.GetValueOrDefault(partnerId);
        var sales = saleAmount.GetValueOrDefault(partnerId);
        var profit = rawProfit.GetValueOrDefault(partnerId);
        var costRec = costRecovered.GetValueOrDefault(partnerId);
        var share = expenseShare.GetValueOrDefault(partnerId);
        var wd = withdrawn.GetValueOrDefault(partnerId);
        var wdSettlement = withdrawnSettlement.GetValueOrDefault(partnerId);
        var settlementIn = settlementReceived.GetValueOrDefault(partnerId);
        var reinv = reinvested.GetValueOrDefault(partnerId);

        // See the identical note in GetDetailAsync - a Settlement Payout is the cash realization of
        // an obligation ExpenseShare already deducted, so only the Direct portion of wd is a new,
        // additional draw against Cash in Hand.
        var totalCashOut = reinv + share + (wd - wdSettlement);
        var (postCashOutSaleCost, postCashOutProfit) = ApplyCashInHandSpillover(costRec, profit, totalCashOut);
        var investedInStock = commitment - costRec;
        var availableToWithdraw = postCashOutSaleCost + postCashOutProfit;

        return new PartnerFinancialSummaryDto
        {
            PartnerId = partnerId,
            PartnerName = partnerName,
            Invested = investedInStock,
            // Lifetime, unreduced - sum of every Sale's cost/profit portion for this partner, ever.
            // Does NOT reflect Reinvested/Expense/Withdrawn - that's what AvailableToWithdraw is for.
            SaleCostRecovered = costRec,
            TotalSaleAmount = sales,
            ProfitEarned = profit,
            ExpenseShare = share,
            Reinvested = reinv,
            Withdrawn = wd,
            WithdrawnSettlement = wdSettlement,
            SettlementReceived = settlementIn,
            // Total stake in the business: current unsold stock value (Invested) + what's actually
            // still available in Cash in Hand (not the lifetime SaleCostRecovered/ProfitEarned above).
            // Delivery charge is deliberately excluded - it's money collected to cover shipping, not
            // business profit, so it never flows into partner equity.
            Balance = investedInStock + availableToWithdraw,
            AvailableToWithdraw = availableToWithdraw
        };
    }

    /// <summary>Each partner's cut of every store expense: a sale-linked expense is prorated by
    /// that partner's share of THAT SALE's own gross profit (matching Reports > Profit & Loss),
    /// while a general expense (rent, salaries — anything not tied to one sale) is split by each
    /// partner's share of total profit earned across all partners.</summary>
    private static Dictionary<int, decimal> ComputeExpenseShareByPartner(
        IReadOnlyList<int> partnerIds, Dictionary<int, decimal> profitByPartner, IReadOnlyList<Expense> expenses, IReadOnlyList<Sale> sales)
    {
        var result = new Dictionary<int, decimal>();
        if (partnerIds.Count == 0)
        {
            return result;
        }

        foreach (var expense in expenses)
        {
            foreach (var partnerId in partnerIds)
            {
                var share = ComputeExpensePartnerShare(expense, partnerId, partnerIds, profitByPartner, sales);
                if (share != 0)
                {
                    result[partnerId] = result.GetValueOrDefault(partnerId) + share;
                }
            }
        }

        return result;
    }

    /// <summary>One partner's share of one expense. Sale-linked expenses are prorated by that
    /// partner's share of that specific sale's gross profit — falling back to nothing charged to
    /// any partner if the sale has zero gross profit, since there's no fair basis to prorate
    /// against. General (non-sale) expenses use the flat overall-profit ratio, unchanged from
    /// before sale-linked expenses existed.</summary>
    private static decimal ComputeExpensePartnerShare(
        Expense expense, int partnerId, IReadOnlyList<int> partnerIds, Dictionary<int, decimal> profitByPartner, IReadOnlyList<Sale> sales)
    {
        if (expense.SaleId is null)
        {
            return expense.Amount * ComputeExpenseRatio(partnerId, partnerIds, profitByPartner);
        }

        var sale = sales.FirstOrDefault(s => s.Id == expense.SaleId);
        if (sale is null)
        {
            return 0m;
        }

        var (saleGrossProfit, profitBySalePartner, _) = ComputeSaleProfitByPartner(sale);
        if (saleGrossProfit == 0)
        {
            return 0m;
        }

        return expense.Amount * (profitBySalePartner.GetValueOrDefault(partnerId) / saleGrossProfit);
    }

    /// <summary>Gross profit for one sale, both as a total and split per partner by the partner
    /// shares on the purchase order that stocked each item — the same calculation
    /// ReportService.GetSaleProfitBreakdownAsync uses, kept in sync so the two stay consistent.</summary>
    private static (decimal TotalGrossProfit, Dictionary<int, decimal> ProfitByPartner, Dictionary<int, decimal> CostByPartner) ComputeSaleProfitByPartner(Sale sale)
    {
        var profitByPartner = new Dictionary<int, decimal>();
        var costByPartner = new Dictionary<int, decimal>();
        decimal totalGrossProfit = 0;

        foreach (var item in sale.Items)
        {
            var itemCost = item.Quantity * item.ProductBatch.CostPrice;
            var itemProfit = item.LineTotal - itemCost;
            totalGrossProfit += itemProfit;

            var shares = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;
            if (shares is null)
            {
                continue;
            }

            foreach (var share in shares)
            {
                var profitAmount = itemProfit * share.SharePercentage / 100m;
                profitByPartner[share.PartnerId] = profitByPartner.GetValueOrDefault(share.PartnerId) + profitAmount;

                var costAmount = itemCost * share.SharePercentage / 100m;
                costByPartner[share.PartnerId] = costByPartner.GetValueOrDefault(share.PartnerId) + costAmount;
            }
        }

        return (totalGrossProfit, profitByPartner, costByPartner);
    }

    private static decimal ComputeExpenseRatio(int partnerId, IReadOnlyList<int> partnerIds, Dictionary<int, decimal> profitByPartner)
    {
        if (partnerIds.Count == 0)
        {
            return 0m;
        }

        var totalProfit = partnerIds.Sum(id => profitByPartner.GetValueOrDefault(id));
        if (totalProfit > 0)
        {
            return profitByPartner.GetValueOrDefault(partnerId) / totalProfit;
        }

        return 1m / partnerIds.Count;
    }

    /// <summary>Invested = every partner share's full commitment (fresh cash + reinvested profit),
    /// not just the fresh-cash (NewAmount) portion — reinvested profit is still real capital tied
    /// up in the business (as stock), it just came from the partner's own earnings instead of new
    /// money. The matching reinvested amount is subtracted back out of ProfitEarned (see
    /// ComputeReinvestedByPartner) so the two changes cancel out and Balance is unaffected — this
    /// only reclassifies how existing money is split between the two figures.</summary>
    private static Dictionary<int, decimal> ComputeInvestedByPartner(IReadOnlyList<PurchaseOrder> orders)
    {
        var result = new Dictionary<int, decimal>();
        foreach (var order in orders)
        {
            foreach (var share in order.PartnerShares)
            {
                var shareAmount = order.TotalAmount * share.SharePercentage / 100m;
                result[share.PartnerId] = result.GetValueOrDefault(share.PartnerId) + shareAmount;
            }
        }

        return result;
    }

    /// <summary>ShareAmount - NewAmount, floored at 0 - and floored to exactly 0 below a small
    /// tolerance. New Amount is rounded to 2 decimals client-side via JS floating-point math on the
    /// Purchase Order form, while ShareAmount here is computed with exact server-side decimal
    /// arithmetic; without this tolerance, that rounding mismatch alone produces a spurious
    /// fraction-of-a-paisa "reinvested" residual - enough to fail a `!= 0` check and create a bogus
    /// "Reinvested ₹0.00" ledger row even when the admin only entered a plain fresh-cash Investment
    /// with New Amount left at the full share.</summary>
    private static decimal ComputeReinvestedAmount(decimal shareAmount, decimal newAmount)
    {
        var reinvested = Math.Max(0, shareAmount - newAmount);
        return reinvested < 0.01m ? 0m : reinvested;
    }

    /// <summary>The profit-funded portion of every partner share (ShareAmount - NewAmount, floored
    /// at 0) — subtracted from ProfitEarned since ComputeInvestedByPartner now counts it as
    /// invested capital instead. Kept separate from the raw profit-by-partner dictionary used for
    /// expense-share ratios, which must stay unaffected by a partner's unrelated choice to
    /// reinvest — that's a capital-structure decision, not something that should shift how general
    /// expenses get split.</summary>
    private static Dictionary<int, decimal> ComputeReinvestedByPartner(IReadOnlyList<PurchaseOrder> orders)
    {
        var result = new Dictionary<int, decimal>();
        foreach (var order in orders)
        {
            foreach (var share in order.PartnerShares)
            {
                var shareAmount = order.TotalAmount * share.SharePercentage / 100m;
                var reinvested = ComputeReinvestedAmount(shareAmount, share.NewAmount);
                if (reinvested != 0)
                {
                    result[share.PartnerId] = result.GetValueOrDefault(share.PartnerId) + reinvested;
                }
            }
        }

        return result;
    }

    private static Dictionary<int, decimal> ComputeProfitByPartner(IReadOnlyList<Sale> sales)
    {
        var result = new Dictionary<int, decimal>();
        foreach (var (partnerId, _, amount) in EnumerateProfitShares(sales))
        {
            result[partnerId] = result.GetValueOrDefault(partnerId) + amount;
        }

        return result;
    }

    /// <summary>Each partner's lifetime share of cost recovered from sales - the portion of a sold
    /// item's original purchase cost that flows back out of Invested in Stock and into Cash in Hand
    /// (as opposed to ProfitEarned, which is the margin on top). See ComputeInvestedByPartner - this
    /// is subtracted from that total-commitment figure to get the current (live) Invested in Stock
    /// value, since stock that's already sold is no longer "invested."</summary>
    private static Dictionary<int, decimal> ComputeCostRecoveredByPartner(IReadOnlyList<Sale> sales)
    {
        var result = new Dictionary<int, decimal>();
        foreach (var (partnerId, _, amount) in EnumerateCostRecoveredShares(sales))
        {
            result[partnerId] = result.GetValueOrDefault(partnerId) + amount;
        }

        return result;
    }

    /// <summary>Per partner, the returned-cost (flows back into Invested in Stock, unconditionally -
    /// the physical stock really did come back) and profit reduction (RefundAmount portion
    /// attributable to the line, minus that same cost basis - so a refund below the original price
    /// leaves the difference as retained profit, giving "restocking fee" behavior for free) for every
    /// SaleReturn. RefundAmount is prorated across a return's lines by each line's original charged
    /// value (SaleItem.LineTotal / Quantity), matching the proration style already used for
    /// expenses/delivery charges (ComputeExpensePartnerShare/ComputeDeliveryChargePartnerShare).</summary>
    // Internal (not private) so ReportService's Profit & Loss report can net out returns the exact
    // same way the Partner Ledger does - keeping the two pages from ever disagreeing on profit.
    internal static (Dictionary<int, decimal> CostByPartner, Dictionary<int, decimal> ProfitReductionByPartner) ComputeReturnedCostAndProfitByPartner(IReadOnlyList<SaleReturn> returns)
    {
        var costByPartner = new Dictionary<int, decimal>();
        var profitReductionByPartner = new Dictionary<int, decimal>();

        foreach (var saleReturn in returns)
        {
            var lineValues = saleReturn.Items.Select(i =>
            {
                var perUnitCharged = i.SaleItem.Quantity == 0 ? 0 : i.SaleItem.LineTotal / i.SaleItem.Quantity;
                return (Item: i, Value: i.Quantity * perUnitCharged);
            }).ToList();

            var totalValue = lineValues.Sum(l => l.Value);

            foreach (var (item, value) in lineValues)
            {
                var refundShareForLine = totalValue == 0 ? 0 : saleReturn.RefundAmount * (value / totalValue);
                var costBasis = item.Quantity * item.SaleItem.ProductBatch.CostPrice;

                var shares = item.SaleItem.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;
                if (shares is null)
                {
                    continue;
                }

                foreach (var share in shares)
                {
                    var costShare = costBasis * share.SharePercentage / 100m;
                    var refundShare = refundShareForLine * share.SharePercentage / 100m;

                    costByPartner[share.PartnerId] = costByPartner.GetValueOrDefault(share.PartnerId) + costShare;
                    profitReductionByPartner[share.PartnerId] = profitReductionByPartner.GetValueOrDefault(share.PartnerId) + (refundShare - costShare);
                }
            }
        }

        return (costByPartner, profitReductionByPartner);
    }

    /// <summary>Splits a partner's Cash in Hand (Sale Cost recovered + Profit) between the two
    /// display sub-columns after cash-out events (Reinvested/Expense Share/Withdrawn) are applied -
    /// draws from Profit first, spilling into Sale Cost only once Profit is exhausted. Which bucket
    /// absorbs a given cash-out doesn't matter for the business (there's no fixed rule), but this
    /// keeps the two sub-columns always summing directly to Balance minus Invested in Stock, with no
    /// hidden subtraction elsewhere - the same convention used per-row in the running Ledger.</summary>
    private static (decimal SaleCostRecovered, decimal ProfitEarned) ApplyCashInHandSpillover(
        decimal costRecoveredLifetime, decimal rawProfit, decimal totalCashOut)
    {
        if (rawProfit >= totalCashOut)
        {
            return (costRecoveredLifetime, rawProfit - totalCashOut);
        }

        return (costRecoveredLifetime - (totalCashOut - rawProfit), 0m);
    }

    /// <summary>Each partner's share of total sale revenue (LineTotal, before deducting cost) —
    /// distinct from ProfitEarned, which is revenue minus cost.</summary>
    private static Dictionary<int, decimal> ComputeSaleAmountByPartner(IReadOnlyList<Sale> sales)
    {
        var result = new Dictionary<int, decimal>();
        foreach (var (partnerId, _, amount) in EnumerateSaleShares(sales))
        {
            result[partnerId] = result.GetValueOrDefault(partnerId) + amount;
        }

        return result;
    }

    private static List<(DateTime Date, decimal Value)> ComputeMonthlyProfitForPartner(IReadOnlyList<Sale> sales, int partnerId)
    {
        return EnumerateProfitShares(sales)
            .Where(s => s.PartnerId == partnerId)
            .GroupBy(s => new DateTime(s.SaleDate.Year, s.SaleDate.Month, 1))
            .Select(g => (Date: g.Key, Value: g.Sum(x => x.Amount)))
            .OrderBy(p => p.Date)
            .ToList();
    }

    private static IEnumerable<(int PartnerId, DateTime SaleDate, decimal Amount)> EnumerateProfitShares(IReadOnlyList<Sale> sales)
    {
        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var profit = item.LineTotal - item.Quantity * item.ProductBatch.CostPrice;
                var shares = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;
                if (shares is null)
                {
                    continue;
                }

                foreach (var share in shares)
                {
                    yield return (share.PartnerId, sale.SaleDate, profit * share.SharePercentage / 100m);
                }
            }
        }
    }

    private static IEnumerable<(int PartnerId, DateTime SaleDate, decimal Amount)> EnumerateCostRecoveredShares(IReadOnlyList<Sale> sales)
    {
        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var cost = item.Quantity * item.ProductBatch.CostPrice;
                var shares = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;
                if (shares is null)
                {
                    continue;
                }

                foreach (var share in shares)
                {
                    yield return (share.PartnerId, sale.SaleDate, cost * share.SharePercentage / 100m);
                }
            }
        }
    }

    private static IEnumerable<(int PartnerId, DateTime SaleDate, decimal Amount)> EnumerateSaleShares(IReadOnlyList<Sale> sales)
    {
        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var shares = item.ProductBatch.PurchaseOrderItem?.PurchaseOrder?.PartnerShares;
                if (shares is null)
                {
                    continue;
                }

                foreach (var share in shares)
                {
                    yield return (share.PartnerId, sale.SaleDate, item.LineTotal * share.SharePercentage / 100m);
                }
            }
        }
    }

    public async Task<YasatikaWalletDto> GetWalletAsync()
    {
        var summaries = await GetAllSummariesAsync();
        var ledger = await GetAllLedgerEntriesAsync();

        // Only movements that actually affect Cash in Hand (AvailableToWithdraw),
        // so the transaction list reconciles 1-to-1 with Balance.
        var walletEntries = ledger
            .Where(e => e.Type is "Sale" or "Sale Return" or "Reinvested" or "Expense Share" or "Withdrawal")
            .ToList();

        return new YasatikaWalletDto
        {
            Balance = summaries.Sum(p => p.AvailableToWithdraw),
            TotalSaleCashIn = summaries.Sum(p => p.SaleCostRecovered + p.ProfitEarned),
            TotalReinvested = summaries.Sum(p => p.Reinvested),
            TotalExpenses = summaries.Sum(p => p.ExpenseShare),
            TotalWithdrawn = summaries.Sum(p => p.Withdrawn - p.WithdrawnSettlement),
            PartnerBalances = summaries
                .Select(p => new WalletPartnerBalanceDto
                {
                    PartnerId = p.PartnerId,
                    PartnerName = p.PartnerName,
                    AvailableBalance = p.AvailableToWithdraw
                })
                .ToList(),
            Transactions = walletEntries
        };
    }
}
