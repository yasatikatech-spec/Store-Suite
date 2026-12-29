using StoreSuiteSM.Api.Contracts;

namespace StoreSuiteSM.Api.Services;

public interface IStorefrontCatalogService
{
    Task<StorefrontCatalogResponse> GetCatalogAsync(
        string? searchTerm,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStock,
        string? sort,
        int page,
        CancellationToken cancellationToken);
}
