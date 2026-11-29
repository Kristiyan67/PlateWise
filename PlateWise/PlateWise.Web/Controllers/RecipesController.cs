using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;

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
    }
}
