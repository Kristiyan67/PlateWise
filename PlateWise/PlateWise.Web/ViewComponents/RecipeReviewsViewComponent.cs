using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;
using PlateWise.Services.Contracts;
using PlateWise.Web.ViewModels.Reviews;

namespace PlateWise.Web.ViewComponents
{
    public class RecipeReviewsViewComponent : ViewComponent
    {
        private readonly IReviewService reviewService;

        public RecipeReviewsViewComponent(IReviewService reviewService)
        {
            this.reviewService = reviewService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int recipeId, string authorId)
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = new RecipeReviewsViewModel
            {
                RecipeId = recipeId,
                Reviews = await reviewService.GetForRecipeAsync(recipeId),
                CurrentUserId = userId,
                IsAdministrator = UserClaimsPrincipal.IsInRole(RoleNames.Administrator),
                IsAuthor = userId != null && userId == authorId,
                HasReviewed = userId != null && await reviewService.HasUserReviewedAsync(recipeId, userId)
            };

            return View(model);
        }
    }
}
