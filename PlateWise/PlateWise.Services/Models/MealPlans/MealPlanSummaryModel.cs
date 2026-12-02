using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Constants;

namespace PlateWise.Services.Models.MealPlans
{
    public class MealPlanSummaryModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate => StartDate.AddDays(ValidationConstants.MealPlan.DaysInPlan - 1);

        public int EntriesCount { get; set; }
    }
}
