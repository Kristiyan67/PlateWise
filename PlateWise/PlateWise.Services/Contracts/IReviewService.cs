using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Reviews;

namespace PlateWise.Services.Contracts
{
    public interface IReviewService
    {
        Task<IReadOnlyList<ReviewModel>> GetForRecipeAsync(int recipeId);

        Task<bool> HasUserReviewedAsync(int recipeId, string userId);

        Task<int> CreateAsync(int recipeId, string userId, ReviewFormModel model);

        Task<int?> DeleteAsync(int reviewId, string userId, bool isAdmin);
    }
}
