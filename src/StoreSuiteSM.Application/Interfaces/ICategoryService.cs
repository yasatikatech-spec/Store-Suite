using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetTopLevelAsync();
    Task<PagedResult<CategoryDto>> GetPagedAsync(string? search, int page, int pageSize);
    Task<CategoryDto?> GetByIdAsync(int id);
    Task<ServiceResult<CategoryDto>> CreateAsync(CategoryDto dto);
    Task<ServiceResult<CategoryDto>> UpdateAsync(CategoryDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
