using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Admin;

namespace PlateWise.Services.Implementations
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly PlateWiseDbContext context;

        public AdminDashboardService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<AdminDashboardModel> GetStatsAsync()
        {
            return new AdminDashboardModel
            {
                UsersCount = await context.Users.CountAsync(),
                RecipesCount = await context.Recipes.CountAsync(),
                CategoriesCount = await context.Categories.CountAsync(c => !c.IsDeleted),
                IngredientsCount = await context.Ingredients.CountAsync(),
                ReviewsCount = await context.Reviews.CountAsync(),
                MealPlansCount = await context.MealPlans.CountAsync()
            };
        }
    }
}
