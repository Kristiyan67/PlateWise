using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using PlateWise.Common.Constants;

namespace PlateWise.Services.Models.MealPlans
{
    public class MealPlanFormModel
    {
        [Required]
        [StringLength(
            ValidationConstants.MealPlan.NameMaxLength,
            MinimumLength = ValidationConstants.MealPlan.NameMinLength)]
        [Display(Name = "Plan name")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Start date")]
        public DateOnly StartDate { get; set; }
    }
}
