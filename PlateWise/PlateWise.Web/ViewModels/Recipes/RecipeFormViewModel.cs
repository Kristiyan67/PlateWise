using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Web.ViewModels.Recipes
{
    public class RecipeFormViewModel : RecipeFormModel
    {
        [BindNever]
        [ValidateNever]
        public int RecipeId { get; set; }

        [BindNever]
        [ValidateNever]
        public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

        [BindNever]
        [ValidateNever]
        public IReadOnlyList<IngredientLookupModel> IngredientOptions { get; set; } = new List<IngredientLookupModel>();

        public static RecipeFormViewModel FromModel(RecipeFormModel source, int recipeId) => new()
        {
            RecipeId = recipeId,
            Title = source.Title,
            Description = source.Description,
            Instructions = source.Instructions,
            PreparationTimeMinutes = source.PreparationTimeMinutes,
            CookingTimeMinutes = source.CookingTimeMinutes,
            Servings = source.Servings,
            Difficulty = source.Difficulty,
            ImageUrl = source.ImageUrl,
            CategoryId = source.CategoryId,
            Ingredients = source.Ingredients.ToList()
        };
    }
}
