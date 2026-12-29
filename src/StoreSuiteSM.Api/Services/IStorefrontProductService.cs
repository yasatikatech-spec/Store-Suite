using StoreSuiteSM.Api.Contracts;

namespace StoreSuiteSM.Api.Services;

public interface IStorefrontProductService
{
    Task<StorefrontProductDetailsResponse?> GetDetailsAsync(int id, CancellationToken cancellationToken);
}
