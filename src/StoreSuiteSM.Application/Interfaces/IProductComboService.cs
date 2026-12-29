using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IProductComboService
{
    Task<IReadOnlyList<ProductComboDto>> GetAllOrderedAsync();
    Task<IReadOnlyList<ProductComboDto>> GetActiveOrderedAsync();
    Task<ProductComboDto?> GetByIdAsync(int id);
    Task<ServiceResult<ProductComboDto>> CreateAsync(ProductComboDto dto);
    Task<ServiceResult<ProductComboDto>> UpdateAsync(ProductComboDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
