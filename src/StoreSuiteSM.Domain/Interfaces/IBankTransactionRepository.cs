using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IBankTransactionRepository : IRepository<BankTransaction>
{
    Task<IReadOnlyList<BankTransaction>> GetOrderedAsync();
}
