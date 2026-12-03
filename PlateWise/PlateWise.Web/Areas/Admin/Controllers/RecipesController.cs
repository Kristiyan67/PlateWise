using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Recipes;
using PlateWise.Web.Areas.Admin.ViewModels;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Areas.Admin.Controllers
{
    public class RecipesController : AdminBaseController
    {
        private const int PageSize = 15;

        private readonly IRecipeService recipeService;

        public RecipesController(IRecipeService recipeService)
        {
            this.recipeService = recipeService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            search = search?.Trim();

            if (search?.Length > ValidationConstants.RecipeFilter.SearchMaxLength)
            {
                search = search[..ValidationConstants.RecipeFilter.SearchMaxLength];
            }

            var result = await recipeService.GetAllAsync(new RecipeFilterModel
            {
                Search = search,
                Page = page,
                PageSize = PageSize
            });

            var routeValues = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(search))
            {
                routeValues["search"] = search;
            }

            var model = new AdminRecipeListViewModel
            {
                Search = search,
                Result = result,
                Paging = new PagingModel
                {
                    Area = "Admin",
                    Controller = "Recipes",
                    Action = nameof(Index),
                    CurrentPage = result.Page,
                    TotalPages = result.TotalPages,
                    RouteValues = routeValues
                }
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var deleted = await recipeService.DeleteAsync(id, userId, isAdmin: true);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["Success"] = "The recipe was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
