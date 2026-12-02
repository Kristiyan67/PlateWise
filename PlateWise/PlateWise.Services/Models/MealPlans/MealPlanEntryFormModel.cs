using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;

namespace PlateWise.Services.Models.MealPlans
{
    public class MealPlanEntryFormModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please select a recipe.")]
        [Display(Name = "Recipe")]
        public int RecipeId { get; set; }

        public DateOnly Date { get; set; }

        [EnumDataType(typeof(MealType))]
        [Display(Name = "Meal")]
        public MealType MealType { get; set; } = MealType.Dinner;

        [Range(ValidationConstants.MealPlanEntry.MinServings, ValidationConstants.MealPlanEntry.MaxServings)]
        public int Servings { get; set; } = 2;
    }
}
