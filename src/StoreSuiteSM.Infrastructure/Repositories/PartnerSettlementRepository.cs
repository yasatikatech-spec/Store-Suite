using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class PartnerSettlementRepository : Repository<PartnerSettlement>, IPartnerSettlementRepository
{
    public PartnerSettlementRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<PartnerSettlement>> GetAllWithPartnersAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(s => s.OwedByPartner)
            .Include(s => s.OwedToPartner)
            .AsNoTracking()
            .OrderByDescending(s => s.SettledDate)
            .ToListAsync(cancellationToken);
}
