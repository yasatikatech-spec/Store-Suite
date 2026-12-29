using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IProductBatchRepository : IRepository<ProductBatch>
{
    Task<ProductBatch?> GetByIdWithProductAsync(int id);
    Task<IReadOnlyList<ProductBatch>> GetByProductIdAsync(int productItemId);

    /// <summary>Same as GetByProductIdAsync, but also loads PurchaseOrderItem.PurchaseOrder - for
    /// the Stock Ledger report, which needs each batch's originating PO number.</summary>
    Task<IReadOnlyList<ProductBatch>> GetByProductIdWithPurchaseOrderAsync(int productItemId);
    Task<IReadOnlyList<ProductBatch>> GetSellableBatchesAsync();
    Task<IReadOnlyList<ProductBatch>> GetAllBatchesAsync();
}
