using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Web.ViewModels.Favorites;
using PlateWise.Web.ViewModels.Shared;
using PlateWise.Web.Notifications;

namespace PlateWise.Web.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly IFavoriteService favoriteService;
        private readonly IActivityNotifier activityNotifier;

        public FavoritesController(IFavoriteService favoriteService, IActivityNotifier activityNotifier)
        {
            this.favoriteService = favoriteService;
            this.activityNotifier = activityNotifier;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private bool IsAjaxRequest => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var result = await favoriteService.GetUserFavoritesAsync(
                userId, page, ValidationConstants.Paging.DefaultPageSize);

            var model = new FavoritesListViewModel
            {
                Result = result,
                Paging = new PagingModel
                {
                    CurrentPage = result.Page,
                    TotalPages = result.TotalPages,
                    Action = nameof(Index)
                }
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Toggle(int recipeId)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            try
            {
                var isFavorite = await favoriteService.ToggleAsync(recipeId, userId);

                if (isFavorite)
                {
                    await activityNotifier.FavoriteAddedAsync(recipeId, userId);
                }

                if (IsAjaxRequest)
                {
                    return Json(new FavoriteToggleResponse(isFavorite));
                }

                TempData["Success"] = isFavorite
                    ? "Recipe saved to your favorites."
                    : "Recipe removed from your favorites.";

                return RedirectToAction("Details", "Recipes", new { id = recipeId });
            }
            catch (BusinessRuleException ex)
            {
                if (IsAjaxRequest)
                {
                    return NotFound();
                }

                TempData["Error"] = ex.Message;
                return RedirectToAction("Index", "Recipes");
            }
        }
    }
}
