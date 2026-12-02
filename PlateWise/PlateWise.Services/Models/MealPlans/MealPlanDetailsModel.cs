using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;

namespace PlateWise.Services.Models.MealPlans
{
    public class MealPlanDetailsModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate => StartDate.AddDays(ValidationConstants.MealPlan.DaysInPlan - 1);

        public List<MealPlanEntryModel> Entries { get; set; } = new();
    }

    public class MealPlanEntryModel
    {
        public int Id { get; set; }

        public DateOnly Date { get; set; }

        public MealType MealType { get; set; }

        public int Servings { get; set; }

        public int RecipeId { get; set; }

        public string RecipeTitle { get; set; } = string.Empty;
    }
}
