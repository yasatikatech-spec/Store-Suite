using System.Reflection;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

var now = DateTime.UtcNow;
var products = new List<ProductItemDto>
{
    Product(1, "Luna", 11, 900m, 0, 1300m, now.AddDays(-2), featured: true),
    Product(2, " luna ", 11, 1000m, 5, null, now.AddDays(-1)),
    Product(3, "Luna", 20, 1200m, 3, null, now.AddDays(-3)),
    Product(4, "Bracelet", 20, 1500m, 2, null, now.AddDays(-4)),
    Product(5, "Pearl", 20, 700m, 0, null, now.AddDays(-5)),
};

var categories = new List<CategoryDto>
{
    new() { Id = 10, Name = "Jewelry", IsActive = true },
    new() { Id = 11, Name = "Bracelets", ParentCategoryId = 10, ParentCategoryName = "Jewelry", IsActive = true },
    new() { Id = 20, Name = "Accessories", IsActive = true },
    new() { Id = 30, Name = "Empty", IsActive = true },
};

var catalog = CreateCatalog(products, categories);
var all = await catalog.GetCatalogAsync(null, null, null, null, null, null, 1, CancellationToken.None);
Assert(all.Categories.Select(category => category.Id).SequenceEqual([20, 10]), "category tiles include active product-bearing parents only");
Assert(all.Products.Count == 4, "same-category variants collapse while same name in another category stays separate");

var luna = all.Products.Single(product => product.RepresentativeId == 1);
Assert(luna.VariantCount == 2 && luna.MinPrice == 900m && luna.MaxPrice == 1000m, "variant prices are grouped");
Assert(!luna.IsOutOfStock && luna.DiscountPercent == 31 && luna.IsFeatured, "group stock, discount, and featured state are aggregated");

var parent = await catalog.GetCatalogAsync(null, 10, null, null, null, null, 1, CancellationToken.None);
Assert(parent.Products.Count == 1 && parent.Subcategories.Single().Id == 11, "top-level category includes its children and their chips");

var stockSearch = await catalog.GetCatalogAsync("pearl", null, null, null, true, null, 1, CancellationToken.None);
Assert(stockSearch.Products.Count == 0, "search and in-stock filter exclude an unavailable product");

var manyProducts = Enumerable.Range(1, 25)
    .Select(id => Product(id, $"Style {id}", 20, 100m + id, 1, null, now.AddMinutes(-id)))
    .ToList();
var pageTwo = await CreateCatalog(manyProducts, categories)
    .GetCatalogAsync(null, null, null, null, null, null, 2, CancellationToken.None);
Assert(pageTwo.TotalCount == 25 && pageTwo.TotalPages == 2 && pageTwo.Products.Count == 1, "catalog pagination uses grouped product counts");

Console.WriteLine("5 storefront catalog checks passed.");

static ProductItemDto Product(
    int id,
    string name,
    int categoryId,
    decimal price,
    int quantity,
    decimal? compareAtPrice,
    DateTime createdAt,
    bool featured = false) => new()
{
    Id = id,
    Sku = $"SKU-{id}",
    Name = name,
    CategoryId = categoryId,
    CategoryName = categoryId == 11 ? "Bracelets" : "Accessories",
    StorefrontPrice = price,
    QuantityInStock = quantity,
    CompareAtPrice = compareAtPrice,
    CreatedAt = createdAt,
    IsFeatured = featured
};

static IStorefrontCatalogService CreateCatalog(
    IReadOnlyList<ProductItemDto> products,
    IReadOnlyList<CategoryDto> categories)
{
    var productService = Stub.Create<IProductItemService>((name, _) => name switch
    {
        "GetPublishedForStorefrontAsync" => Task.FromResult(products),
        _ => throw new InvalidOperationException(name)
    });
    var categoryService = Stub.Create<ICategoryService>((name, _) => name switch
    {
        "GetAllAsync" => Task.FromResult(categories),
        _ => throw new InvalidOperationException(name)
    });

    return new StorefrontCatalogService(productService, categoryService);
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

public class Stub : DispatchProxy
{
    public Func<string, object?[]?, object?> Handler { get; set; } = null!;

    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        Handler(method!.Name, args);

    public static T Create<T>(Func<string, object?[]?, object?> handler) where T : class
    {
        var proxy = Create<T, Stub>();
        ((Stub)(object)proxy).Handler = handler;
        return proxy;
    }
}
