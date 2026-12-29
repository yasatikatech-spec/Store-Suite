using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class PartnerWithdrawalRepository : Repository<PartnerWithdrawal>, IPartnerWithdrawalRepository
{
    public PartnerWithdrawalRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<PartnerWithdrawal>> GetAllWithPartnerAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(w => w.Partner)
            .AsNoTracking()
            .OrderByDescending(w => w.WithdrawalDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PartnerWithdrawal>> GetByPartnerIdAsync(int partnerId) =>
        await DbSet.Include(w => w.Partner)
            .AsNoTracking()
            .Where(w => w.PartnerId == partnerId)
            .OrderByDescending(w => w.WithdrawalDate)
            .ToListAsync();
}
