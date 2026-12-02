using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Enums;

namespace PlateWise.Services.Models.MealPlans
{
    public class ShoppingListModel
    {
        public int PlanId { get; set; }

        public string PlanName { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public List<ShoppingListItemModel> Items { get; set; } = new();
    }

    public class ShoppingListItemModel
    {
        public string IngredientName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public MeasurementUnit Unit { get; set; }
    }
}
