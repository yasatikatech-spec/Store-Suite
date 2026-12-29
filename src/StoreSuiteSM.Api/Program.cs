using System.Globalization;
using System.Text.Json.Serialization;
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
    options.Cookie.Name = "Yasatika.Admin.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Yasatika.Admin.Api";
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

app.UseExceptionHandler();
app.UseStatusCodePages();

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
