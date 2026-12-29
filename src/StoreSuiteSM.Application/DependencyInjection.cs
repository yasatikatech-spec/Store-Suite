using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Services;

namespace StoreSuiteSM.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMemoryCache();

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductItemService, ProductItemService>();
        services.AddScoped<IProductBatchService, ProductBatchService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<ISaleEstimationService, SaleEstimationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IProductTypeService, ProductTypeService>();
        services.AddScoped<IOnlineOrderService, OnlineOrderService>();
        services.AddScoped<IPartnerFinanceService, PartnerFinanceService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IExpenseCategoryService, ExpenseCategoryService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<IProductReviewService, ProductReviewService>();
        services.AddScoped<IProductComboService, ProductComboService>();
        services.AddScoped<ICustomerFeedbackPhotoService, CustomerFeedbackPhotoService>();
        services.AddScoped<IStockNotificationRequestService, StockNotificationRequestService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IStockCorrectionService, StockCorrectionService>();
        services.AddScoped<IBankTransactionService, BankTransactionService>();

        return services;
    }
}
