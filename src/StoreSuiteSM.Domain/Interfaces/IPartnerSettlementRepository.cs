using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IPartnerSettlementRepository : IRepository<PartnerSettlement>
{
    Task<IReadOnlyList<PartnerSettlement>> GetAllWithPartnersAsync(CancellationToken cancellationToken = default);
}
