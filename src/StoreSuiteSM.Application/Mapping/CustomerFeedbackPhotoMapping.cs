using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class CustomerFeedbackPhotoMapping
{
    public static CustomerFeedbackPhotoDto ToDto(this CustomerFeedbackPhoto entity) => new()
    {
        Id = entity.Id,
        ImageUrl = entity.ImageUrl,
        CreatedAt = entity.CreatedAt,
        IsFeatured = entity.IsFeatured,
        CustomerName = entity.CustomerName,
        Rating = entity.Rating
    };
}
