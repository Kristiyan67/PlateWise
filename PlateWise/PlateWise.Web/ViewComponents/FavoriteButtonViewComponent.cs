using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;
using PlateWise.Web.ViewModels.Favorites;

namespace PlateWise.Web.ViewComponents
{
    public class FavoriteButtonViewComponent : ViewComponent
    {
        private readonly IFavoriteService favoriteService;

        public FavoriteButtonViewComponent(IFavoriteService favoriteService)
        {
            this.favoriteService = favoriteService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int recipeId)
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = new FavoriteButtonViewModel
            {
                RecipeId = recipeId,
                IsAuthenticated = userId != null,
                IsFavorite = userId != null && await favoriteService.IsFavoriteAsync(recipeId, userId)
            };

            return View(model);
        }
    }
}
