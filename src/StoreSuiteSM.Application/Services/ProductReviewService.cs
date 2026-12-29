using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ProductReviewService : IProductReviewService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductReviewService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<ProductReviewDto>> SubmitAsync(int productItemId, string customerName, int rating, string comment)
    {
        if (rating is < 1 or > 5)
        {
            return ServiceResult<ProductReviewDto>.Failure("Rating must be between 1 and 5.");
        }

        customerName = customerName?.Trim() ?? string.Empty;
        comment = comment?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > 100)
        {
            return ServiceResult<ProductReviewDto>.Failure("Please enter your name (up to 100 characters).");
        }

        if (string.IsNullOrWhiteSpace(comment) || comment.Length > 1000)
        {
            return ServiceResult<ProductReviewDto>.Failure("Please enter a review (up to 1000 characters).");
        }

        var product = await _unitOfWork.ProductItems.GetByIdAsync(productItemId);
        if (product is null)
        {
            return ServiceResult<ProductReviewDto>.Failure("Product not found.");
        }

        var review = new ProductReview
        {
            ProductItemId = productItemId,
            CustomerName = customerName,
            Rating = rating,
            Comment = comment,
            IsApproved = false,
            IsFeatured = false
        };

        await _unitOfWork.ProductReviews.AddAsync(review);
        await _unitOfWork.SaveChangesAsync();

        review.ProductItem = product;
        return ServiceResult<ProductReviewDto>.Success(review.ToDto());
    }

    public async Task<IReadOnlyList<ProductReviewDto>> GetApprovedForProductAsync(int productItemId)
    {
        var reviews = await _unitOfWork.ProductReviews.GetApprovedForProductAsync(productItemId);
        return reviews.Select(r => r.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<ProductReviewDto>> GetFeaturedForHomeAsync(int limit = 6)
    {
        var reviews = await _unitOfWork.ProductReviews.GetFeaturedApprovedAsync(limit);
        return reviews.Select(r => r.ToDto()).ToList();
    }

    public async Task<PagedResult<ProductReviewDto>> GetPagedAsync(string? search, bool? isApproved, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.ProductReviews.GetPagedAsync(search, isApproved, page, pageSize);
        return new PagedResult<ProductReviewDto>
        {
            Items = items.Select(r => r.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public Task<int> GetPendingCountAsync() => _unitOfWork.ProductReviews.CountPendingAsync();

    public async Task<ServiceResult> ApproveAsync(int id)
    {
        var review = await _unitOfWork.ProductReviews.GetByIdAsync(id);
        if (review is null)
        {
            return ServiceResult.Failure("Review not found.");
        }

        review.IsApproved = true;
        review.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.ProductReviews.Update(review);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetFeaturedAsync(int id, bool isFeatured)
    {
        var review = await _unitOfWork.ProductReviews.GetByIdAsync(id);
        if (review is null)
        {
            return ServiceResult.Failure("Review not found.");
        }

        if (isFeatured && !review.IsApproved)
        {
            return ServiceResult.Failure("Only approved reviews can be featured.");
        }

        review.IsFeatured = isFeatured;
        review.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.ProductReviews.Update(review);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var review = await _unitOfWork.ProductReviews.GetByIdAsync(id);
        if (review is null)
        {
            return ServiceResult.Failure("Review not found.");
        }

        _unitOfWork.ProductReviews.Remove(review);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
