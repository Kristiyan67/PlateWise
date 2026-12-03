using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Admin
{
    public class AdminDashboardModel
    {
        public int UsersCount { get; set; }

        public int RecipesCount { get; set; }

        public int CategoriesCount { get; set; }

        public int IngredientsCount { get; set; }

        public int ReviewsCount { get; set; }

        public int MealPlansCount { get; set; }
    }
}
