using PlateWise.Common.Constants;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Implementations;
using PlateWise.Services.Models.Recipes;
using PlateWise.Tests.Helpers;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Tests.ServiceTests
{
    public class RecipeServiceSearchTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly RecipeService service;

        public RecipeServiceSearchTests()
        {
            context = TestDbContextFactory.Create();
            service = new RecipeService(context);
        }

        [Fact]
        public async Task GetAllAsync_WithNullFilter_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetAllAsync(null!));
        }

        [Fact]
        public async Task GetAllAsync_WithSearch_MatchesTitle()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, author, category, "Banitsa");
            await TestSeed.AddRecipeAsync(context, author, category, "Moussaka");

            var result = await service.GetAllAsync(new RecipeFilterModel { Search = "Banit" });

            Assert.Single(result.Items);
            Assert.Equal("Banitsa", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_WithSearch_MatchesIngredientName()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var feta = await TestSeed.AddIngredientAsync(context, "Feta cheese");
            var salad = await TestSeed.AddRecipeAsync(context, author, category, "Shopska salad");
            await TestSeed.AddRecipeAsync(context, author, category, "Pancakes");
            context.RecipeIngredients.Add(new RecipeIngredient
            {
                RecipeId = salad.Id,
                IngredientId = feta.Id,
                Quantity = 100,
                Unit = MeasurementUnit.Gram
            });
            await context.SaveChangesAsync();

            var result = await service.GetAllAsync(new RecipeFilterModel { Search = "Feta" });

            Assert.Single(result.Items);
            Assert.Equal("Shopska salad", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByCategory()
        {
            var author = await TestSeed.AddUserAsync(context);
            var soup = await TestSeed.AddCategoryAsync(context, "Soup");
            var dessert = await TestSeed.AddCategoryAsync(context, "Dessert");
            await TestSeed.AddRecipeAsync(context, author, soup, "Tarator");
            await TestSeed.AddRecipeAsync(context, author, dessert, "Baklava");

            var result = await service.GetAllAsync(new RecipeFilterModel { CategoryId = dessert.Id });

            Assert.Single(result.Items);
            Assert.Equal("Baklava", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByDifficulty()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, author, category, "Easy one", difficulty: Difficulty.Easy);
            await TestSeed.AddRecipeAsync(context, author, category, "Hard one", difficulty: Difficulty.Hard);

            var result = await service.GetAllAsync(new RecipeFilterModel { Difficulty = Difficulty.Hard });

            Assert.Single(result.Items);
            Assert.Equal("Hard one", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByMaxTotalMinutes()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, author, category, "Quick", preparationMinutes: 5, cookingMinutes: 10);
            await TestSeed.AddRecipeAsync(context, author, category, "Slow", preparationMinutes: 30, cookingMinutes: 90);

            var result = await service.GetAllAsync(new RecipeFilterModel { MaxMinutes = 30 });

            Assert.Single(result.Items);
            Assert.Equal("Quick", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_ExcludesDeletedRecipes()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var deleted = await TestSeed.AddRecipeAsync(context, author, category, "Deleted");
            await TestSeed.AddRecipeAsync(context, author, category, "Visible");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetAllAsync(new RecipeFilterModel());

            Assert.Equal(1, result.TotalCount);
            Assert.Equal("Visible", result.Items[0].Title);
        }

        [Fact]
        public async Task GetAllAsync_PaginatesResults()
        {
            await SeedFiveRecipesAsync();

            var result = await service.GetAllAsync(new RecipeFilterModel { PageSize = 2, Page = 3 });

            Assert.Single(result.Items);
            Assert.Equal("Recipe 5", result.Items[0].Title);
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);
        }

        [Fact]
        public async Task GetAllAsync_WithPageBeyondLastPage_ReturnsLastPage()
        {
            await SeedFiveRecipesAsync();

            var result = await service.GetAllAsync(new RecipeFilterModel { PageSize = 2, Page = 99 });

            Assert.Equal(3, result.Page);
            Assert.Single(result.Items);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(-4, 1)]
        [InlineData(100000, ValidationConstants.Paging.MaxPageSize)]
        public async Task GetAllAsync_ClampsPageSize(int requested, int expected)
        {
            var result = await service.GetAllAsync(new RecipeFilterModel { PageSize = requested });

            Assert.Equal(expected, result.PageSize);
        }

        [Fact]
        public async Task GetAllAsync_SortsByTitle()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, author, category, "Cake");
            await TestSeed.AddRecipeAsync(context, author, category, "Apple pie");
            await TestSeed.AddRecipeAsync(context, author, category, "Bread");

            var result = await service.GetAllAsync(new RecipeFilterModel { Sort = RecipeSorting.TitleAscending });

            Assert.Equal(new[] { "Apple pie", "Bread", "Cake" }, result.Items.Select(r => r.Title));
        }

        [Fact]
        public async Task GetAllAsync_SortsByQuickest()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, author, category, "Slow", preparationMinutes: 60, cookingMinutes: 60);
            await TestSeed.AddRecipeAsync(context, author, category, "Fast", preparationMinutes: 5, cookingMinutes: 5);

            var result = await service.GetAllAsync(new RecipeFilterModel { Sort = RecipeSorting.Quickest });

            Assert.Equal(new[] { "Fast", "Slow" }, result.Items.Select(r => r.Title));
        }

        private async Task SeedFiveRecipesAsync()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var now = DateTime.UtcNow;

            for (var i = 1; i <= 5; i++)
            {
                await TestSeed.AddRecipeAsync(context, author, category, $"Recipe {i}", now.AddMinutes(-i));
            }
        }

        public void Dispose() => context.Dispose();
    }
}
