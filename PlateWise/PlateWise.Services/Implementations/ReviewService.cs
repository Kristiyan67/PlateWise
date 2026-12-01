using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Reviews;

namespace PlateWise.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private const int MaxReviewsShown = 50;

        private readonly PlateWiseDbContext context;

        public ReviewService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<IReadOnlyList<ReviewModel>> GetForRecipeAsync(int recipeId)
        {
            return await context.Reviews
                .AsNoTracking()
                .Where(r => r.RecipeId == recipeId)
                .OrderByDescending(r => r.CreatedOn)
                .ThenByDescending(r => r.Id)
                .Take(MaxReviewsShown)
                .Select(r => new ReviewModel
                {
                    Id = r.Id,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    UserId = r.UserId,
                    AuthorName = r.User.DisplayName,
                    CreatedOn = r.CreatedOn
                })
                .ToListAsync();
        }

        public async Task<bool> HasUserReviewedAsync(int recipeId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            return await context.Reviews.AnyAsync(r => r.RecipeId == recipeId && r.UserId == userId);
        }

        public async Task<int> CreateAsync(int recipeId, string userId, ReviewFormModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            if (model.Rating < ValidationConstants.Review.MinRating
                || model.Rating > ValidationConstants.Review.MaxRating)
            {
                throw new BusinessRuleException(
                    $"The rating must be between {ValidationConstants.Review.MinRating} and {ValidationConstants.Review.MaxRating}.");
            }

            var recipe = await context.Recipes
                .AsNoTracking()
                .Where(r => r.Id == recipeId)
                .Select(r => new { r.AuthorId })
                .FirstOrDefaultAsync();

            if (recipe == null)
            {
                throw new BusinessRuleException("The recipe does not exist.");
            }

            if (recipe.AuthorId == userId)
            {
                throw new BusinessRuleException("You can't review your own recipe.");
            }

            if (await HasUserReviewedAsync(recipeId, userId))
            {
                throw new BusinessRuleException("You have already reviewed this recipe.");
            }

            var review = new Review
            {
                RecipeId = recipeId,
                UserId = userId,
                Rating = model.Rating,
                Comment = model.Comment.Trim()
            };

            context.Reviews.Add(review);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new BusinessRuleException("You have already reviewed this recipe.");
            }

            return review.Id;
        }

        public async Task<int?> DeleteAsync(int reviewId, string userId, bool isAdmin)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var review = await context.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return null;
            }

            if (!isAdmin && review.UserId != userId)
            {
                throw new ForbiddenOperationException("You can only delete your own reviews.");
            }

            review.IsDeleted = true;
            await context.SaveChangesAsync();

            return review.RecipeId;
        }
    }
}
