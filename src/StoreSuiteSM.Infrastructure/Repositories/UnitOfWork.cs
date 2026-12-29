using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    private ICategoryRepository? _categories;
    private IProductItemRepository? _productItems;
    private IProductBatchRepository? _productBatches;
    private IPurchaseOrderRepository? _purchaseOrders;
    private ISaleRepository? _sales;
    private ISaleReturnRepository? _saleReturns;
    private ISaleEstimationRepository? _saleEstimations;
    private IPartnerRepository? _partners;
    private IProductTypeRepository? _productTypes;
    private IOnlineOrderRepository? _onlineOrders;
    private IPartnerWithdrawalRepository? _partnerWithdrawals;
    private IExpenseRepository? _expenses;
    private IExpenseCategoryRepository? _expenseCategories;
    private IPartnerSettlementRepository? _partnerSettlements;
    private IBannerRepository? _banners;
    private IProductReviewRepository? _productReviews;
    private IProductComboRepository? _productCombos;
    private ICustomerFeedbackPhotoRepository? _customerFeedbackPhotos;
    private IStockNotificationRequestRepository? _stockNotificationRequests;
    private ICouponRepository? _coupons;
    private IStockCorrectionRepository? _stockCorrections;
    private IBankTransactionRepository? _bankTransactions;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public ICategoryRepository Categories => _categories ??= new CategoryRepository(_context);
    public IProductItemRepository ProductItems => _productItems ??= new ProductItemRepository(_context);
    public IProductBatchRepository ProductBatches => _productBatches ??= new ProductBatchRepository(_context);
    public IPurchaseOrderRepository PurchaseOrders => _purchaseOrders ??= new PurchaseOrderRepository(_context);
    public ISaleRepository Sales => _sales ??= new SaleRepository(_context);
    public ISaleReturnRepository SaleReturns => _saleReturns ??= new SaleReturnRepository(_context);
    public ISaleEstimationRepository SaleEstimations => _saleEstimations ??= new SaleEstimationRepository(_context);
    public IPartnerRepository Partners => _partners ??= new PartnerRepository(_context);
    public IProductTypeRepository ProductTypes => _productTypes ??= new ProductTypeRepository(_context);
    public IOnlineOrderRepository OnlineOrders => _onlineOrders ??= new OnlineOrderRepository(_context);
    public IPartnerWithdrawalRepository PartnerWithdrawals => _partnerWithdrawals ??= new PartnerWithdrawalRepository(_context);
    public IExpenseRepository Expenses => _expenses ??= new ExpenseRepository(_context);
    public IExpenseCategoryRepository ExpenseCategories => _expenseCategories ??= new ExpenseCategoryRepository(_context);
    public IPartnerSettlementRepository PartnerSettlements => _partnerSettlements ??= new PartnerSettlementRepository(_context);
    public IBannerRepository Banners => _banners ??= new BannerRepository(_context);
    public IProductReviewRepository ProductReviews => _productReviews ??= new ProductReviewRepository(_context);
    public IProductComboRepository ProductCombos => _productCombos ??= new ProductComboRepository(_context);
    public ICustomerFeedbackPhotoRepository CustomerFeedbackPhotos => _customerFeedbackPhotos ??= new CustomerFeedbackPhotoRepository(_context);
    public IStockNotificationRequestRepository StockNotificationRequests => _stockNotificationRequests ??= new StockNotificationRequestRepository(_context);
    public ICouponRepository Coupons => _coupons ??= new CouponRepository(_context);
    public IStockCorrectionRepository StockCorrections => _stockCorrections ??= new StockCorrectionRepository(_context);
    public IBankTransactionRepository BankTransactions => _bankTransactions ??= new BankTransactionRepository(_context);

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

    public async Task<IUnitOfWorkTransaction> BeginSerializableTransactionAsync() =>
        new UnitOfWorkTransaction(await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable));

    private sealed class UnitOfWorkTransaction(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        public Task CommitAsync() => transaction.CommitAsync();
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
