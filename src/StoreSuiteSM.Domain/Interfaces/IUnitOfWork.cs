namespace StoreSuiteSM.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    ICategoryRepository Categories { get; }
    IProductItemRepository ProductItems { get; }
    IProductBatchRepository ProductBatches { get; }
    IPurchaseOrderRepository PurchaseOrders { get; }
    ISaleRepository Sales { get; }
    ISaleReturnRepository SaleReturns { get; }
    ISaleEstimationRepository SaleEstimations { get; }
    IPartnerRepository Partners { get; }
    IProductTypeRepository ProductTypes { get; }
    IOnlineOrderRepository OnlineOrders { get; }
    IPartnerWithdrawalRepository PartnerWithdrawals { get; }
    IExpenseRepository Expenses { get; }
    IExpenseCategoryRepository ExpenseCategories { get; }
    IPartnerSettlementRepository PartnerSettlements { get; }
    IBannerRepository Banners { get; }
    IProductReviewRepository ProductReviews { get; }
    IProductComboRepository ProductCombos { get; }
    ICustomerFeedbackPhotoRepository CustomerFeedbackPhotos { get; }
    IStockNotificationRequestRepository StockNotificationRequests { get; }
    ICouponRepository Coupons { get; }
    IStockCorrectionRepository StockCorrections { get; }
    IBankTransactionRepository BankTransactions { get; }

    Task<int> SaveChangesAsync();
    Task<IUnitOfWorkTransaction> BeginSerializableTransactionAsync();
}
