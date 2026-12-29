using StoreSuiteSM.Api.Contracts;

namespace StoreSuiteSM.Api.Services;

public interface IStorefrontContentService
{
    Task<StorefrontHomeResponse> GetHomeAsync(CancellationToken cancellationToken);
    Task<StorefrontPublicSettingsResponse> GetPublicSettingsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<StorefrontComboResponse>> GetCombosAsync();
    Task<StorefrontComboResponse?> GetComboAsync(int id);
    Task<IReadOnlyList<StorefrontProductResponse>> GetOffersAsync(CancellationToken cancellationToken);
}
