using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IProductComboRepository : IRepository<ProductCombo>
{
    Task<IReadOnlyList<ProductCombo>> GetAllOrderedAsync();
    Task<IReadOnlyList<ProductCombo>> GetActiveOrderedAsync();
    Task<ProductCombo?> GetByIdWithItemsAsync(int id);
}
