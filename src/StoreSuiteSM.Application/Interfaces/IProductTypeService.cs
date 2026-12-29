using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IProductTypeService
{
    Task<IReadOnlyList<ProductTypeDto>> GetAllAsync();
    Task<ProductTypeDto?> GetByIdAsync(int id);
    Task<ServiceResult<ProductTypeDto>> CreateAsync(ProductTypeDto dto);
    Task<ServiceResult<ProductTypeDto>> UpdateAsync(ProductTypeDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
