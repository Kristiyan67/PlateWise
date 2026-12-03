using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Data;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class AdminDashboardServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context = TestDbContextFactory.Create();

        [Fact]
        public async Task GetStatsAsync_OnEmptyDatabase_ReturnsZeros()
        {
            var stats = await new AdminDashboardService(context).GetStatsAsync();

            Assert.Equal(0, stats.UsersCount);
            Assert.Equal(0, stats.RecipesCount);
            Assert.Equal(0, stats.MealPlansCount);
        }

        [Fact]
        public async Task GetStatsAsync_CountsEverythingAndSkipsDeletedItems()
        {
            var author = await TestSeed.AddUserAsync(context, "Author");
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category, "Visible");
            var deleted = await TestSeed.AddRecipeAsync(context, author, category, "Deleted");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();
            await TestSeed.AddIngredientAsync(context);
            await TestSeed.AddReviewAsync(context, recipe, reviewer);
            await TestSeed.AddMealPlanAsync(context, author);

            var stats = await new AdminDashboardService(context).GetStatsAsync();

            Assert.Equal(2, stats.UsersCount);
            Assert.Equal(1, stats.RecipesCount);
            Assert.Equal(1, stats.CategoriesCount);
            Assert.Equal(1, stats.IngredientsCount);
            Assert.Equal(1, stats.ReviewsCount);
            Assert.Equal(1, stats.MealPlansCount);
        }

        public void Dispose() => context.Dispose();
    }
}
