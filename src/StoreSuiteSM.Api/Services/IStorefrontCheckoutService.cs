using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.Common;

namespace StoreSuiteSM.Api.Services;

public interface IStorefrontCheckoutService
{
    Task<ServiceResult<StorefrontCheckoutResponse>> PlaceOrderAsync(
        StorefrontCheckoutRequest request,
        CancellationToken cancellationToken);
}
