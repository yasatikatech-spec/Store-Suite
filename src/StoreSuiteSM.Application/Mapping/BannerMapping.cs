using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class BannerMapping
{
    public static BannerDto ToDto(this Banner entity) => new()
    {
        Id = entity.Id,
        ImageUrl = entity.ImageUrl,
        LinkUrl = entity.LinkUrl,
        DisplayOrder = entity.DisplayOrder,
        IsActive = entity.IsActive
    };
}
