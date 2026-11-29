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
        public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

        [BindNever]
        [ValidateNever]
        public IReadOnlyList<IngredientLookupModel> IngredientOptions { get; set; } = new List<IngredientLookupModel>();
    }
}
