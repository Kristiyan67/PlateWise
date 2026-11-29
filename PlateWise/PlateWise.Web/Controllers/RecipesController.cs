using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using PlateWise.Services.Exceptions;
using PlateWise.Web.ViewModels.Recipes;

namespace PlateWise.Web.Controllers
{
    public class RecipesController : Controller
    {
        private const int LatestRecipesCount = 12;

        private readonly IRecipeService recipeService;
        private readonly ICategoryService categoryService;
        private readonly IIngredientService ingredientService;

        public RecipesController(
            IRecipeService recipeService,
            ICategoryService categoryService,
            IIngredientService ingredientService)
        {
            this.recipeService = recipeService;
            this.categoryService = categoryService;
            this.ingredientService = ingredientService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var recipes = await recipeService.GetLatestAsync(LatestRecipesCount);
            return View(recipes);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var recipe = await recipeService.GetDetailsAsync(id);

            if (recipe == null)
            {
                return NotFound();
            }

            return View(recipe);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Create()
        {
            var model = new RecipeFormViewModel();

            model.Ingredients.Add(new Services.Models.Recipes.RecipeIngredientInputModel());

            await PopulateOptionsAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(RecipeFormViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                await PopulateOptionsAsync(model);
                return View(model);
            }

            try
            {
                var id = await recipeService.CreateAsync(model, userId);

                TempData["Success"] = "Your recipe was created.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateOptionsAsync(model);
                return View(model);
            }
        }

        private async Task PopulateOptionsAsync(RecipeFormViewModel model)
        {
            var categories = await categoryService.GetAllAsync();

            model.Categories = categories
                .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
                .ToList();

            model.IngredientOptions = await ingredientService.GetAllAsync();
        }
    }
}
