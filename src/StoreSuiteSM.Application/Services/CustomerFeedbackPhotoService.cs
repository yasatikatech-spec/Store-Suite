using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class CustomerFeedbackPhotoService : ICustomerFeedbackPhotoService
{
    private readonly IUnitOfWork _unitOfWork;

    public CustomerFeedbackPhotoService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<CustomerFeedbackPhotoDto>> SubmitAsync(string imageUrl, string? customerName, int? rating)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return ServiceResult<CustomerFeedbackPhotoDto>.Failure("Photo upload failed.");
        }

        if (rating is < 1 or > 5)
        {
            return ServiceResult<CustomerFeedbackPhotoDto>.Failure("Please choose a rating between 1 and 5 stars.");
        }

        var photo = new CustomerFeedbackPhoto
        {
            ImageUrl = imageUrl,
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? null : customerName.Trim(),
            Rating = rating
        };

        await _unitOfWork.CustomerFeedbackPhotos.AddAsync(photo);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<CustomerFeedbackPhotoDto>.Success(photo.ToDto());
    }

    public async Task<IReadOnlyList<CustomerFeedbackPhotoDto>> GetAllAsync()
    {
        var photos = await _unitOfWork.CustomerFeedbackPhotos.GetAllNewestFirstAsync();
        return photos.Select(p => p.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<CustomerFeedbackPhotoDto>> GetFeaturedAsync(int limit = 12)
    {
        var photos = await _unitOfWork.CustomerFeedbackPhotos.GetFeaturedAsync(limit);
        return photos.Select(p => p.ToDto()).ToList();
    }

    public async Task<CustomerFeedbackPhotoDto?> GetByIdAsync(int id)
    {
        var photo = await _unitOfWork.CustomerFeedbackPhotos.GetByIdAsync(id);
        return photo?.ToDto();
    }

    public async Task<ServiceResult> SetFeaturedAsync(int id, bool isFeatured)
    {
        var photo = await _unitOfWork.CustomerFeedbackPhotos.GetByIdAsync(id);
        if (photo is null)
        {
            return ServiceResult.Failure("Photo not found.");
        }

        photo.IsFeatured = isFeatured;
        photo.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.CustomerFeedbackPhotos.Update(photo);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var photo = await _unitOfWork.CustomerFeedbackPhotos.GetByIdAsync(id);
        if (photo is null)
        {
            return ServiceResult.Failure("Photo not found.");
        }

        _unitOfWork.CustomerFeedbackPhotos.Remove(photo);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
