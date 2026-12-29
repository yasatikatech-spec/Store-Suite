using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class BannerService : IBannerService
{
    private readonly IUnitOfWork _unitOfWork;

    public BannerService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<BannerDto>> GetAllOrderedAsync()
    {
        var banners = await _unitOfWork.Banners.GetAllOrderedAsync();
        return banners.Select(b => b.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<BannerDto>> GetActiveOrderedAsync()
    {
        var banners = await _unitOfWork.Banners.GetActiveOrderedAsync();
        return banners.Select(b => b.ToDto()).ToList();
    }

    public async Task<BannerDto?> GetByIdAsync(int id)
    {
        var banner = await _unitOfWork.Banners.GetByIdAsync(id);
        return banner?.ToDto();
    }

    public async Task<ServiceResult<BannerDto>> CreateAsync(BannerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ImageUrl))
        {
            return ServiceResult<BannerDto>.Failure("Banner image is required.");
        }

        var banner = new Banner
        {
            ImageUrl = dto.ImageUrl,
            LinkUrl = dto.LinkUrl,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive
        };

        await _unitOfWork.Banners.AddAsync(banner);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<BannerDto>.Success(banner.ToDto());
    }

    public async Task<ServiceResult<BannerDto>> UpdateAsync(BannerDto dto)
    {
        var banner = await _unitOfWork.Banners.GetByIdAsync(dto.Id);
        if (banner is null)
        {
            return ServiceResult<BannerDto>.Failure("Banner not found.");
        }

        if (string.IsNullOrWhiteSpace(dto.ImageUrl))
        {
            return ServiceResult<BannerDto>.Failure("Banner image is required.");
        }

        banner.ImageUrl = dto.ImageUrl;
        banner.LinkUrl = dto.LinkUrl;
        banner.DisplayOrder = dto.DisplayOrder;
        banner.IsActive = dto.IsActive;
        banner.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Banners.Update(banner);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<BannerDto>.Success(banner.ToDto());
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var banner = await _unitOfWork.Banners.GetByIdAsync(id);
        if (banner is null)
        {
            return ServiceResult.Failure("Banner not found.");
        }

        _unitOfWork.Banners.Remove(banner);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
