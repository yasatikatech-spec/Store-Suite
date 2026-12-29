using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IPartnerWithdrawalRepository : IRepository<PartnerWithdrawal>
{
    Task<IReadOnlyList<PartnerWithdrawal>> GetAllWithPartnerAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PartnerWithdrawal>> GetByPartnerIdAsync(int partnerId);
}
