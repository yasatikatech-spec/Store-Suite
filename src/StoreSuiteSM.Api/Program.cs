using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Api.Controllers;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Middleware;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure;
using StoreSuiteSM.Infrastructure.Identity;
using StoreSuiteSM.Infrastructure.Services;
using StoreSuiteSM.Infrastructure.Persistence;

var inrCulture = new CultureInfo("en-IN");
CultureInfo.DefaultThreadCurrentCulture = inrCulture;
CultureInfo.DefaultThreadCurrentUICulture = inrCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "store_suite API";
    document.Info.Description = "Shared API for the store_suite React Storefront and Admin apps. Endpoint tags indicate whether an operation belongs to the Storefront or Admin.";
    return Task.CompletedTask;
}));
builder.Services.AddProblemDetails();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddScoped<IStorefrontCatalogService, StorefrontCatalogService>();
builder.Services.AddScoped<IStorefrontProductService, StorefrontProductService>();
builder.Services.AddScoped<IStorefrontCheckoutService, StorefrontCheckoutService>();
builder.Services.AddScoped<IStorefrontContentService, StorefrontContentService>();
builder.Services.AddScoped<ApiAntiforgeryFilter>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IProductImageCleanupService, ProductImageCleanupService>();
builder.Services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();
builder.Services.AddScoped<IBusinessTypeSeederService, BusinessTypeSeederService>();

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();
builder.Services.AddAuthentication()
    .AddCookie(SuperAdminController.AuthScheme, options =>
    {
        options.Cookie.Name = "StoreSuite.SuperAdmin";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "StoreSuite.Admin.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "StoreSuite.Admin.Api";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("ReactClients", policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    }
}));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var masterConn = builder.Configuration.GetConnectionString("MasterConnection")
        ?? builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("No database connection string configured.");
    await TenantProvisioningService.EnsurePostgresDatabaseExistsAsync(masterConn);

    var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
    await masterDb.Database.EnsureCreatedAsync();

    // Ensure subscription_plans and new tenant subscription columns exist even if storesuite_master was created earlier
    await masterDb.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS subscription_plans (
            "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
            "Code" character varying(50) NOT NULL UNIQUE,
            "Name" character varying(100) NOT NULL,
            "Description" character varying(500),
            "MonthlyPrice" numeric(18,2) NOT NULL DEFAULT 0,
            "IsActive" boolean NOT NULL DEFAULT TRUE,
            "SortOrder" integer NOT NULL DEFAULT 0,
            "EnabledModulesJson" text NOT NULL DEFAULT '[]',
            "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
            "UpdatedAt" timestamp with time zone
        );
        CREATE TABLE IF NOT EXISTS business_types (
            "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
            "Code" character varying(50) NOT NULL UNIQUE,
            "Name" character varying(100) NOT NULL,
            "IsActive" boolean NOT NULL DEFAULT TRUE,
            "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
            "UpdatedAt" timestamp with time zone
        );
        ALTER TABLE tenants ADD COLUMN IF NOT EXISTS "BusinessTypeId" integer REFERENCES business_types("Id") ON DELETE SET NULL;
        ALTER TABLE tenants ADD COLUMN IF NOT EXISTS "SubscriptionPlanId" integer REFERENCES subscription_plans("Id") ON DELETE SET NULL;
        ALTER TABLE tenants ADD COLUMN IF NOT EXISTS "SubscriptionStatus" character varying(30) NOT NULL DEFAULT 'Active';
        ALTER TABLE tenants ADD COLUMN IF NOT EXISTS "SubscriptionExpiresAt" timestamp with time zone;
        """);

    await TenantProvisioningService.SeedBusinessTypesAsync(masterDb);
    await TenantProvisioningService.SeedDefaultPlansAsync(masterDb);

    if (!await masterDb.SuperAdminAccounts.AnyAsync())
    {
        var superEmail = builder.Configuration["SuperAdmin:Email"] ?? "superadmin@storesuite.local";
        var superPassword = builder.Configuration["SuperAdmin:Password"] ?? "SuperAdmin@123";
        var hasher = new PasswordHasher<SuperAdminAccount>();
        var account = new SuperAdminAccount
        {
            Email = superEmail,
            DisplayName = "Platform SuperAdmin",
            IsActive = true
        };
        account.PasswordHash = hasher.HashPassword(account, superPassword);
        masterDb.SuperAdminAccounts.Add(account);
        await masterDb.SaveChangesAsync();
    }

    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.Migrate();

    var provisioningService = scope.ServiceProvider.GetRequiredService<ITenantProvisioningService>();
    await provisioningService.MigrateAllTenantsAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var permissionService = scope.ServiceProvider.GetRequiredService<IRolePermissionService>();
    await TenantProvisioningService.SeedRolesAndPermissionsAsync(dbContext, roleManager, permissionService);

    if (await userManager.FindByNameAsync("admin") is null)
    {
        var defaultAdmin = new ApplicationUser
        {
            UserName = "admin",
            Email = "admin@storesuite.local",
            EmailConfirmed = true
        };
        var createResult = await userManager.CreateAsync(defaultAdmin, "admin123");
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(defaultAdmin, BuiltInRoles.Admin);
        }
    }
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("ReactClients");
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();

app.Run();
