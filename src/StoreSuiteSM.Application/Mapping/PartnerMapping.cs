using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class PartnerMapping
{
    public static PartnerDto ToDto(this Partner entity, string? userEmail = null) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        ContactNumber = entity.ContactNumber,
        IsActive = entity.IsActive,
        DefaultPurchaseSharePercentage = entity.DefaultPurchaseSharePercentage,
        UserId = entity.UserId,
        UserEmail = userEmail
    };
}
