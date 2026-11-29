using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Web.ViewModels.Recipes
{
    public class IngredientRowViewModel
    {
        public string Index { get; set; } = string.Empty;

        public RecipeIngredientInputModel Input { get; set; } = new();

        public IReadOnlyList<IngredientLookupModel> Options { get; set; } = new List<IngredientLookupModel>();
    }
}
