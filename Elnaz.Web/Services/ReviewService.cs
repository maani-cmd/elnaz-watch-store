using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Services;

public interface IReviewService
{
    Task<bool> CanUserReviewProductAsync(string userId, int productId);
    Task<ServiceResult> AddReviewAsync(string userId, int productId, int rating, string comment);
    Task<List<Review>> GetAllReviewsForAdminAsync();
    Task<ServiceResult> ToggleHideReviewAsync(int reviewId);
    Task<ServiceResult> DeleteReviewAsync(int reviewId);
}

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _context;

    public ReviewService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> CanUserReviewProductAsync(string userId, int productId)
    {
        var alreadyReviewed = await _context.Reviews
            .AnyAsync(r => r.UserId == userId && r.ProductId == productId);

        if (alreadyReviewed)
            return false;

        return await _context.Orders
            .AnyAsync(o =>
                o.UserId == userId &&
                o.Status == OrderStatus.Delivered &&
                o.Items.Any(oi => oi.ProductId == productId));
    }

    public async Task<ServiceResult> AddReviewAsync(string userId, int productId, int rating, string comment)
    {
        if (rating < 1 || rating > 5)
            return new ServiceResult(false, "Rating must be between 1 and 5 stars.");

        if (string.IsNullOrWhiteSpace(comment))
            return new ServiceResult(false, "Please write a short review comment.");

        var canReview = await CanUserReviewProductAsync(userId, productId);
        if (!canReview)
            return new ServiceResult(false, "Only customers who have received this watch (and haven't reviewed it yet) can submit a review.");

        _context.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = rating,
            Comment = comment.Trim(),
            IsHidden = false,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Thank you! Your review has been published.");
    }

    public Task<List<Review>> GetAllReviewsForAdminAsync() =>
        _context.Reviews
            .Include(r => r.Product)
            .Include(r => r.User)
                .ThenInclude(u => u.Profile)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

    public async Task<ServiceResult> ToggleHideReviewAsync(int reviewId)
    {
        var review = await _context.Reviews.FindAsync(reviewId);
        if (review == null)
            return new ServiceResult(false, "Review not found.");

        review.IsHidden = !review.IsHidden;
        await _context.SaveChangesAsync();
        return new ServiceResult(true, review.IsHidden ? "Review hidden from store." : "Review is now visible.");
    }

    public async Task<ServiceResult> DeleteReviewAsync(int reviewId)
    {
        var review = await _context.Reviews.FindAsync(reviewId);
        if (review == null)
            return new ServiceResult(false, "Review not found.");

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Review deleted.");
    }
}
