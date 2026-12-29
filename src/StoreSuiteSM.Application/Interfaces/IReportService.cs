using StoreSuiteSM.Application.DTOs.Reports;

namespace StoreSuiteSM.Application.Interfaces;

public interface IReportService
{
    Task<IReadOnlyList<StockReportItemDto>> GetStockReportAsync(int? categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesReportItemDto>> GetSalesReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<SalesReportLineItemDto>> GetSalesReportItemsAsync(ReportFilterDto filter);
    Task<IReadOnlyList<PurchaseReportItemDto>> GetPurchaseReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<PurchaseReportLineItemDto>> GetPurchaseReportItemsAsync(ReportFilterDto filter);
    Task<IReadOnlyList<ProfitLossReportItemDto>> GetProfitLossReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<PartnerProfitShareDto>> GetPartnerProfitSharesAsync(ReportFilterDto filter);
    Task<IReadOnlyList<SaleProfitItemDto>> GetSaleProfitBreakdownAsync(int saleId);
    Task<IReadOnlyList<SaleReturnReportItemDto>> GetSaleReturnsReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<StockLedgerEntryDto>> GetStockLedgerAsync(int productItemId);
    Task<IReadOnlyList<PaymentReportItemDto>> GetCustomerPaymentReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<PaymentReportItemDto>> GetSupplierPaymentReportAsync(ReportFilterDto filter);
    Task<CashFlowReportDto> GetCashFlowReportAsync(ReportFilterDto filter);
    Task<IReadOnlyList<PartnerWithdrawalReportItemDto>> GetPartnerWithdrawalReportAsync(ReportFilterDto filter);
}
