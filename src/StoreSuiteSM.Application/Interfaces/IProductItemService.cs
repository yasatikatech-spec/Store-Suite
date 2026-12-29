using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IProductItemService
{
    Task<IReadOnlyList<ProductItemDto>> GetAllAsync();
    Task<PagedResult<ProductItemDto>> GetPagedAsync(string? search, int? categoryId, bool? isPublishedOnline, string? stockFilter, string? sortBy, string? sortDir, int page, int pageSize);
    Task<ProductItemDto?> GetByIdAsync(int id);
    Task<IReadOnlyList<ProductItemDto>> GetLowStockAsync();

    /// <summary>Products the storefront may sell: published, active, priced, and in stock.</summary>
    Task<IReadOnlyList<ProductItemDto>> GetPublishedForStorefrontAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductItemDto>> CreateAsync(ProductItemDto dto);
    Task<ServiceResult<ProductItemDto>> UpdateAsync(ProductItemDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
