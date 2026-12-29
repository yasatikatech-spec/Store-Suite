using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IStockCorrectionRepository : IRepository<StockCorrection>
{
    /// <summary>Full history, newest first, with product/batch detail loaded - for the
    /// StockCorrections admin list page.</summary>
    Task<IReadOnlyList<StockCorrection>> GetAllWithDetailsAsync();

    /// <summary>Every correction against any batch of one product - for Stock Ledger, which folds
    /// this in alongside Purchase/Sale/Return movements.</summary>
    Task<IReadOnlyList<StockCorrection>> GetByProductIdAsync(int productItemId);
}
