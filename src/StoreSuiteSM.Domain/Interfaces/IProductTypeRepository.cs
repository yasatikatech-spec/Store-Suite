using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IProductTypeRepository : IRepository<ProductType>
{
    Task<ProductType?> GetByIdWithAttributesAsync(int id);
    Task<IReadOnlyList<ProductType>> GetAllWithAttributesAsync();
    Task<bool> IsInUseAsync(int productTypeId);
}
