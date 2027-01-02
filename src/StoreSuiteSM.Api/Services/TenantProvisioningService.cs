using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Identity;
using StoreSuiteSM.Infrastructure.Persistence;
using StoreSuiteSM.Infrastructure.Services;

namespace StoreSuiteSM.Api.Services;

public interface ITenantProvisioningService
{
    Task<IReadOnlyList<TenantSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant)> CreateTenantAsync(
        CreateTenantRequest request, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant)> UpdateTenantAsync(
        int id, UpdateTenantRequest request, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant, BusinessTypeSeedResult? SeedResult)> AssignBusinessTypeAndSeedAsync(
        int id, int businessTypeId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? Error)> DeleteTenantAsync(int id, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? Error)> MigrateTenantAsync(int id, CancellationToken cancellationToken = default);
    Task MigrateAllTenantsAsync(CancellationToken cancellationToken = default);
}

public sealed record TenantSummaryDto(
    int Id,
    string Name,
    string Slug,
    string? CustomDomain,
    int? BusinessTypeId,
    string? BusinessTypeName,
    int? SubscriptionPlanId,
    string PlanName,
    string SubscriptionStatus,
    DateTime? SubscriptionExpiresAt,
    bool IsActive,
    string DatabaseName,
    DateTime CreatedAt);

public sealed record CreateTenantRequest(
    string Name,
    string Slug,
    string PlanName,
    string AdminEmail,
    string AdminPassword,
    int? BusinessTypeId = null,
    string? CustomDomain = null,
    string? ConnectionString = null,
    int? SubscriptionPlanId = null,
    string? SubscriptionStatus = null,
    DateTime? SubscriptionExpiresAt = null);

public sealed record UpdateTenantRequest(
    string Name,
    string PlanName,
    string? CustomDomain,
    bool IsActive,
    int? SubscriptionPlanId = null,
    string? SubscriptionStatus = null,
    DateTime? SubscriptionExpiresAt = null);

public sealed partial class TenantProvisioningService(
    MasterDbContext masterDb,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<TenantProvisioningService> logger) : ITenantProvisioningService
{
    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,48}[a-z0-9]$")]
    private static partial Regex SlugRegex();

    public async Task<IReadOnlyList<TenantSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await masterDb.Tenants
            .AsNoTracking()
            .Include(t => t.BusinessType)
            .Include(t => t.SubscriptionPlan)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return tenants.Select(ToSummary).ToList();
    }

    public async Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant)> CreateTenantAsync(
        CreateTenantRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var slug = request.Slug.Trim().ToLowerInvariant();
        var email = request.AdminEmail.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return (false, "Company name is required.", null);
        if (!SlugRegex().IsMatch(slug))
            return (false, "Slug must be 3-50 characters, lowercase letters, numbers, or hyphens.", null);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.AdminPassword))
            return (false, "Initial admin email and password are required.", null);
        if (!request.BusinessTypeId.HasValue || request.BusinessTypeId.Value <= 0)
            return (false, "Business Type is required.", null);

        var businessType = await masterDb.BusinessTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BusinessTypeId.Value && b.IsActive, cancellationToken);
        if (businessType is null)
            return (false, "Selected business type is invalid or inactive.", null);

        if (await masterDb.Tenants.AnyAsync(t => t.Slug == slug, cancellationToken))
            return (false, $"A company with slug '{slug}' already exists.", null);

        var plan = await ResolvePlanAsync(request.SubscriptionPlanId, request.PlanName, cancellationToken);

        var connectionString = string.IsNullOrWhiteSpace(request.ConnectionString)
            ? BuildTenantConnectionString(slug)
            : request.ConnectionString.Trim();

        try
        {
            await EnsurePostgresDatabaseExistsAsync(connectionString, cancellationToken);
        }
        catch (Exception ex)
        {
            return (false, $"Could not create tenant database: {ex.Message}", null);
        }

        var targetStatus = string.IsNullOrWhiteSpace(request.SubscriptionStatus) ? "Active" : request.SubscriptionStatus.Trim();
        var tenant = new Tenant
        {
            Name = name,
            Slug = slug,
            CustomDomain = string.IsNullOrWhiteSpace(request.CustomDomain) ? null : request.CustomDomain.Trim().ToLowerInvariant(),
            ConnectionString = connectionString,
            BusinessTypeId = businessType.Id,
            SubscriptionPlanId = plan?.Id,
            PlanName = plan?.Name ?? (string.IsNullOrWhiteSpace(request.PlanName) ? "Basic" : request.PlanName.Trim()),
            SubscriptionStatus = "Provisioning",
            SubscriptionExpiresAt = request.SubscriptionExpiresAt.HasValue
                ? DateTime.SpecifyKind(request.SubscriptionExpiresAt.Value, DateTimeKind.Utc)
                : null,
            IsActive = true
        };

        masterDb.Tenants.Add(tenant);
        await masterDb.SaveChangesAsync(cancellationToken);

        var tenantId = tenant.Id;
        var tenantName = tenant.Name;
        var tenantSlug = tenant.Slug;
        var tenantCustomDomain = tenant.CustomDomain;
        var tenantPlanName = tenant.PlanName;
        var businessTypeCode = businessType.Code;
        var adminPassword = request.AdminPassword;

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                tenantContext.SetTenant(new TenantInfo(
                    tenantId, tenantName, tenantSlug, tenantCustomDomain,
                    connectionString, tenantPlanName, true));

                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await dbContext.Database.MigrateAsync();

                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var permissionService = scope.ServiceProvider.GetRequiredService<IRolePermissionService>();

                await SeedRolesAndPermissionsAsync(dbContext, roleManager, permissionService);

                if (!await dbContext.StoreSettings.AnyAsync())
                {
                    dbContext.StoreSettings.Add(new StoreSettings
                    {
                        StoreName = tenantName,
                        StoreUrl = StorefrontUrlHelper.ResolveDefaultStoreUrl(configuration, tenantContext.CurrentTenant)
                    });
                    await dbContext.SaveChangesAsync();
                }

                var businessTypeSeeder = scope.ServiceProvider.GetRequiredService<IBusinessTypeSeederService>();
                await businessTypeSeeder.SeedAsync(dbContext, businessTypeCode);

                var existingUser = await userManager.FindByNameAsync(email);
                if (existingUser is null)
                {
                    var adminUser = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true
                    };
                    var userResult = await userManager.CreateAsync(adminUser, adminPassword);
                    if (!userResult.Succeeded)
                    {
                        logger.LogError(
                            "Failed creating initial admin user for tenant {TenantSlug}: {Errors}",
                            tenantSlug,
                            string.Join(" ", userResult.Errors.Select(e => e.Description)));
                    }
                    else
                    {
                        await userManager.AddToRoleAsync(adminUser, BuiltInRoles.Admin);
                    }
                }

                var bgMasterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
                var tracked = await bgMasterDb.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
                if (tracked is not null)
                {
                    tracked.SubscriptionStatus = targetStatus;
                    tracked.UpdatedAt = DateTime.UtcNow;
                    await bgMasterDb.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background provisioning failed for tenant {TenantSlug} (Id: {TenantId}).", tenantSlug, tenantId);
                try
                {
                    using var errScope = scopeFactory.CreateScope();
                    var errMasterDb = errScope.ServiceProvider.GetRequiredService<MasterDbContext>();
                    var tracked = await errMasterDb.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
                    if (tracked is not null)
                    {
                        tracked.SubscriptionStatus = "Failed";
                        tracked.IsActive = false;
                        tracked.UpdatedAt = DateTime.UtcNow;
                        await errMasterDb.SaveChangesAsync();
                    }
                }
                catch (Exception innerEx)
                {
                    logger.LogError(innerEx, "Failed updating error status for tenant {TenantSlug}.", tenantSlug);
                }
            }
        }, CancellationToken.None);

        tenant.BusinessType = businessType;
        tenant.SubscriptionPlan = plan;
        return (true, null, ToSummary(tenant));
    }

    public async Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant)> UpdateTenantAsync(
        int id, UpdateTenantRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return (false, "Company name is required.", null);

        var tenant = await masterDb.Tenants
            .Include(t => t.BusinessType)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tenant is null) return (false, "Company not found.", null);

        var plan = await ResolvePlanAsync(request.SubscriptionPlanId, request.PlanName, cancellationToken);

        tenant.Name = request.Name.Trim();
        tenant.SubscriptionPlanId = plan?.Id ?? tenant.SubscriptionPlanId;
        tenant.PlanName = plan?.Name ?? (string.IsNullOrWhiteSpace(request.PlanName) ? tenant.PlanName : request.PlanName.Trim());
        tenant.SubscriptionStatus = string.IsNullOrWhiteSpace(request.SubscriptionStatus) ? tenant.SubscriptionStatus : request.SubscriptionStatus.Trim();
        tenant.SubscriptionExpiresAt = request.SubscriptionExpiresAt.HasValue
            ? DateTime.SpecifyKind(request.SubscriptionExpiresAt.Value, DateTimeKind.Utc)
            : null;
        tenant.CustomDomain = string.IsNullOrWhiteSpace(request.CustomDomain) ? null : request.CustomDomain.Trim().ToLowerInvariant();
        tenant.IsActive = request.IsActive;
        tenant.UpdatedAt = DateTime.UtcNow;

        await masterDb.SaveChangesAsync(cancellationToken);
        return (true, null, ToSummary(tenant));
    }

    public async Task<(bool Succeeded, string? Error)> MigrateTenantAsync(int id, CancellationToken cancellationToken = default)
    {
        var tenant = await masterDb.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tenant is null) return (false, "Company not found.");

        using var scope = scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(new TenantInfo(
            tenant.Id, tenant.Name, tenant.Slug, tenant.CustomDomain,
            tenant.ConnectionString, tenant.PlanName, tenant.IsActive));

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
        return (true, null);
    }

    public async Task<(bool Succeeded, string? Error, TenantSummaryDto? Tenant, BusinessTypeSeedResult? SeedResult)> AssignBusinessTypeAndSeedAsync(
        int id, int businessTypeId, CancellationToken cancellationToken = default)
    {
        var tenant = await masterDb.Tenants
            .Include(t => t.SubscriptionPlan)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tenant is null)
            return (false, "Company not found.", null, null);

        var businessType = await masterDb.BusinessTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == businessTypeId && b.IsActive, cancellationToken);
        if (businessType is null)
            return (false, "Selected business type is invalid or inactive.", null, null);

        tenant.BusinessTypeId = businessType.Id;
        tenant.UpdatedAt = DateTime.UtcNow;
        await masterDb.SaveChangesAsync(cancellationToken);
        tenant.BusinessType = businessType;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.SetTenant(new TenantInfo(
                tenant.Id, tenant.Name, tenant.Slug, tenant.CustomDomain,
                tenant.ConnectionString, tenant.PlanName, tenant.IsActive));

            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);

            var seeder = scope.ServiceProvider.GetRequiredService<IBusinessTypeSeederService>();
            var seedResult = await seeder.SeedAsync(dbContext, businessType.Code, cancellationToken);

            return (true, null, ToSummary(tenant), seedResult);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed assigning/seeding business type {Code} for tenant {TenantSlug}.", businessType.Code, tenant.Slug);
            return (false, ex.InnerException?.Message ?? ex.Message, null, null);
        }
    }

    public async Task<(bool Succeeded, string? Error)> DeleteTenantAsync(int id, CancellationToken cancellationToken = default)
    {
        var tenant = await masterDb.Tenants.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tenant is null) return (false, "Company not found.");

        masterDb.Tenants.Remove(tenant);
        await masterDb.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task MigrateAllTenantsAsync(CancellationToken cancellationToken = default)
    {
        var tenantIds = await masterDb.Tenants
            .AsNoTracking()
            .Select(t => new { t.Id, t.Slug })
            .ToListAsync(cancellationToken);

        foreach (var tenant in tenantIds)
        {
            try
            {
                await MigrateTenantAsync(tenant.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to apply automatic migrations for tenant {TenantSlug} (Id: {TenantId}).", tenant.Slug, tenant.Id);
            }
        }
    }

    private async Task<SubscriptionPlan?> ResolvePlanAsync(int? planId, string? planName, CancellationToken ct)
    {
        if (planId.HasValue)
        {
            return await masterDb.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId.Value, ct);
        }
        if (!string.IsNullOrWhiteSpace(planName))
        {
            var normalized = planName.Trim().ToLowerInvariant();
            return await masterDb.SubscriptionPlans.FirstOrDefaultAsync(
                p => p.Code.ToLower() == normalized || p.Name.ToLower() == normalized, ct);
        }
        return await masterDb.SubscriptionPlans.OrderBy(p => p.SortOrder).FirstOrDefaultAsync(ct);
    }

    private string BuildTenantConnectionString(string slug)
    {
        var template = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");
        var builder = new NpgsqlConnectionStringBuilder(template)
        {
            Database = $"storesuite_tenant_{slug.Replace('-', '_')}"
        };
        return builder.ConnectionString;
    }

    public static async Task EnsurePostgresDatabaseExistsAsync(string tenantConnectionString, CancellationToken cancellationToken = default)
    {
        var targetBuilder = new NpgsqlConnectionStringBuilder(tenantConnectionString);
        var dbName = targetBuilder.Database;
        if (string.IsNullOrWhiteSpace(dbName))
            throw new InvalidOperationException("Target database name is missing in connection string.");

        var adminBuilder = new NpgsqlConnectionStringBuilder(tenantConnectionString)
        {
            Database = "postgres"
        };

        await using var conn = new NpgsqlConnection(adminBuilder.ConnectionString);
        await conn.OpenAsync(cancellationToken);

        await using var checkCmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", conn);
        checkCmd.Parameters.AddWithValue("name", dbName);
        var exists = await checkCmd.ExecuteScalarAsync(cancellationToken) is not null;

        if (!exists)
        {
            var safeDbName = dbName.Replace("\"", "\"\"");
            await using var createCmd = new NpgsqlCommand($"CREATE DATABASE \"{safeDbName}\"", conn);
            await createCmd.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public static async Task SeedBusinessTypesAsync(MasterDbContext masterDb)
    {
        var defaults = new (string Code, string Name)[]
        {
            ("textile", "Textile"),
            ("furniture", "Furniture"),
            ("cycle-shop", "Cycle Shop"),
            ("fancy-shop", "Fancy Shop"),
            ("chappal-shop", "Chappal Shop"),
            ("other", "Other")
        };

        var existingCodes = (await masterDb.BusinessTypes.Select(b => b.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var (code, name) in defaults)
        {
            if (existingCodes.Contains(code)) continue;
            masterDb.BusinessTypes.Add(new BusinessType { Code = code, Name = name, IsActive = true });
            added = true;
        }

        if (added)
        {
            await masterDb.SaveChangesAsync();
        }
    }

    public static async Task SeedDefaultPlansAsync(MasterDbContext masterDb)
    {
        if (await masterDb.SubscriptionPlans.AnyAsync()) return;

        var basicModules = new[]
        {
            AppModule.Dashboard, AppModule.ProductTypes, AppModule.Categories,
            AppModule.Products, AppModule.Batches, AppModule.Sales, AppModule.StockAlerts
        };

        var standardModules = basicModules.Concat(new[]
        {
            AppModule.QrLabels, AppModule.OnlineStore, AppModule.PurchaseOrders, AppModule.StockCorrections, AppModule.Expenses,
            AppModule.Reports, AppModule.Banners, AppModule.Coupons,
            AppModule.Reviews, AppModule.FeedbackPhotos, AppModule.Combos
        }).Distinct().ToArray();

        var premiumModules = AppModule.All.Select(m => m.Key).ToArray();

        masterDb.SubscriptionPlans.AddRange(
            new SubscriptionPlan
            {
                Code = "Basic",
                Name = "Basic",
                Description = "Essential POS, catalog, batch stock & alerts for small stores.",
                MonthlyPrice = 999m,
                IsActive = true,
                SortOrder = 1,
                EnabledModulesJson = JsonSerializer.Serialize(basicModules)
            },
            new SubscriptionPlan
            {
                Code = "Standard",
                Name = "Standard",
                Description = "Full inventory, purchase orders, expenses, reports & storefront marketing.",
                MonthlyPrice = 2499m,
                IsActive = true,
                SortOrder = 2,
                EnabledModulesJson = JsonSerializer.Serialize(standardModules)
            },
            new SubscriptionPlan
            {
                Code = "Premium",
                Name = "Premium",
                Description = "Complete suite including Partner equity/wallet, Bank ledger & Role access.",
                MonthlyPrice = 4999m,
                IsActive = true,
                SortOrder = 3,
                EnabledModulesJson = JsonSerializer.Serialize(premiumModules)
            });

        await masterDb.SaveChangesAsync();
    }

    public static async Task SeedRolesAndPermissionsAsync(
        ApplicationDbContext dbContext,
        RoleManager<IdentityRole> roleManager,
        IRolePermissionService permissionService)
    {
        foreach (var roleName in BuiltInRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var adminRole = await roleManager.FindByNameAsync(BuiltInRoles.Admin);
        if (adminRole is not null && !await dbContext.RolePermissions.AnyAsync(p => p.RoleId == adminRole.Id))
        {
            var allEnabled = AppModule.All.Select(m => new RolePermissionItemDto { ModuleKey = m.Key, IsEnabled = true }).ToList();
            await permissionService.UpdateRolePermissionsAsync(adminRole.Id, allEnabled);
        }

        foreach (var roleName in new[] { BuiltInRoles.Manager, BuiltInRoles.Staff })
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null || await dbContext.RolePermissions.AnyAsync(p => p.RoleId == role.Id))
            {
                continue;
            }

            var defaultPermissions = AppModule.All
                .Select(m => new RolePermissionItemDto { ModuleKey = m.Key, IsEnabled = m.Key != AppModule.Roles })
                .ToList();
            await permissionService.UpdateRolePermissionsAsync(role.Id, defaultPermissions);
        }

        foreach (var role in await roleManager.Roles.ToListAsync())
        {
            var existingModuleKeys = await dbContext.RolePermissions
                .Where(p => p.RoleId == role.Id)
                .Select(p => p.ModuleKey)
                .ToListAsync();

            var missingModules = AppModule.All.Where(m => !existingModuleKeys.Contains(m.Key)).ToList();
            foreach (var module in missingModules)
            {
                dbContext.RolePermissions.Add(new RolePermission { RoleId = role.Id, ModuleKey = module.Key, IsEnabled = true });
            }
        }

        await dbContext.SaveChangesAsync();
    }

    private static TenantSummaryDto ToSummary(Tenant tenant)
    {
        string dbName;
        try
        {
            dbName = new NpgsqlConnectionStringBuilder(tenant.ConnectionString).Database ?? "unknown";
        }
        catch
        {
            dbName = "custom";
        }

        return new TenantSummaryDto(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.CustomDomain,
            tenant.BusinessTypeId,
            tenant.BusinessType?.Name,
            tenant.SubscriptionPlanId,
            tenant.SubscriptionPlan?.Name ?? tenant.PlanName,
            tenant.SubscriptionStatus,
            tenant.SubscriptionExpiresAt,
            tenant.IsActive,
            dbName,
            tenant.CreatedAt);
    }
}
