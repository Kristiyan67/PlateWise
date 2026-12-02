using Microsoft.AspNetCore.Mvc.Rendering;
using PlateWise.Services.Models.MealPlans;

namespace PlateWise.Web.ViewModels.MealPlans
{
    public class MealPlanDetailsViewModel
    {
        public MealPlanDetailsModel Plan { get; set; } = new();

        public MealPlanEntryFormModel Form { get; set; } = new();

        public IReadOnlyList<SelectListItem> RecipeOptions { get; set; } = new List<SelectListItem>();
    }
}
