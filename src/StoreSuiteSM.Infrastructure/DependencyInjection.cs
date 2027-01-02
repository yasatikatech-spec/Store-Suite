using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Export;
using StoreSuiteSM.Infrastructure.Import;
using StoreSuiteSM.Infrastructure.MultiTenancy;
using StoreSuiteSM.Infrastructure.Persistence;
using StoreSuiteSM.Infrastructure.Repositories;
using StoreSuiteSM.Infrastructure.Services;
using StoreSuiteSM.Infrastructure.Settings;

namespace StoreSuiteSM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var defaultConnectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
        var masterConnectionString = configuration.GetConnectionString("MasterConnection") ?? defaultConnectionString;

        services.AddScoped<ITenantContext, TenantContext>();

        services.AddDbContext<MasterDbContext>(options => options.UseNpgsql(masterConnectionString));

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            var tenantContext = sp.GetRequiredService<ITenantContext>();
            var conn = tenantContext.CurrentTenant?.ConnectionString ?? defaultConnectionString;
            options.UseNpgsql(conn);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddKeyedScoped<IExportService, ExcelExportService>(ExportFormat.Excel);
        services.AddKeyedScoped<IExportService, CsvExportService>(ExportFormat.Csv);

        services.AddScoped<IStoreSettingsService, StoreSettingsService>();
        services.AddScoped<IPurchaseOrderExcelImportService, PurchaseOrderExcelImportService>();
        services.AddScoped<IVariantMigrationService, VariantMigrationService>();
        services.AddScoped<IProductVariantService, ProductVariantService>();

        services.AddHttpContextAccessor();
        services.AddSingleton<ICloudinaryImageService, CloudinaryImageService>();

        return services;
    }
}
