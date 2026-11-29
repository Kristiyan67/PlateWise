using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Services.Models.Recipes;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class RecipeServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly RecipeService service;

        public RecipeServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new RecipeService(context);
        }

        //  GetLatestAsync

        [Fact]
        public async Task GetLatestAsync_ReturnsNewestFirstAndRespectsCount()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var now = DateTime.UtcNow;
            await TestSeed.AddRecipeAsync(context, author, category, "Oldest", now.AddDays(-3));
            await TestSeed.AddRecipeAsync(context, author, category, "Newest", now);
            await TestSeed.AddRecipeAsync(context, author, category, "Middle", now.AddDays(-1));

            var result = await service.GetLatestAsync(2);

            Assert.Equal(new[] { "Newest", "Middle" }, result.Select(r => r.Title));
        }

        [Fact]
        public async Task GetLatestAsync_ExcludesDeletedRecipes()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var deleted = await TestSeed.AddRecipeAsync(context, author, category, "Deleted");
            await TestSeed.AddRecipeAsync(context, author, category, "Visible");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetLatestAsync(10);

            Assert.Single(result);
            Assert.Equal("Visible", result[0].Title);
        }

        [Fact]
        public async Task GetLatestAsync_CalculatesTotalTimeAndMapsNames()
        {
            var author = await TestSeed.AddUserAsync(context, "Chef Boris");
            var category = await TestSeed.AddCategoryAsync(context, "Soup");
            await TestSeed.AddRecipeAsync(context, author, category);

            var result = await service.GetLatestAsync(1);

            Assert.Equal(30, result[0].TotalTimeMinutes);
            Assert.Equal("Soup", result[0].CategoryName);
            Assert.Equal("Chef Boris", result[0].AuthorName);
            Assert.Equal(0, result[0].ReviewsCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task GetLatestAsync_WithNonPositiveCount_Throws(int count)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetLatestAsync(count));
        }

        //  GetDetailsAsync

        [Fact]
        public async Task GetDetailsAsync_WithMissingId_ReturnsNull()
        {
            var result = await service.GetDetailsAsync(999);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetDetailsAsync_ForSoftDeletedRecipe_ReturnsNull()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category);
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetDetailsAsync(recipe.Id);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetDetailsAsync_ReturnsIngredientsAndRatingSummary()
        {
            var author = await TestSeed.AddUserAsync(context);
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            var eggs = await TestSeed.AddIngredientAsync(context, "Eggs");
            var recipe = await TestSeed.AddRecipeAsync(context, author, category, "Pancakes");

            context.RecipeIngredients.AddRange(
                new RecipeIngredient { RecipeId = recipe.Id, IngredientId = flour.Id, Quantity = 200, Unit = MeasurementUnit.Gram },
                new RecipeIngredient { RecipeId = recipe.Id, IngredientId = eggs.Id, Quantity = 2, Unit = MeasurementUnit.Piece });
            context.Reviews.AddRange(
                new Review { RecipeId = recipe.Id, UserId = author.Id, Rating = 5, Comment = "Excellent!" },
                new Review { RecipeId = recipe.Id, UserId = reviewer.Id, Rating = 3, Comment = "It was okay." });
            await context.SaveChangesAsync();

            var result = await service.GetDetailsAsync(recipe.Id);

            Assert.NotNull(result);
            Assert.Equal("Pancakes", result.Title);
            Assert.Equal(author.Id, result.AuthorId);
            Assert.Equal(2, result.ReviewsCount);
            Assert.Equal(4.0, result.AverageRating, 1);
            Assert.Equal(new[] { "Eggs", "Flour" }, result.Ingredients.Select(i => i.IngredientName));
            Assert.Equal(200m, result.Ingredients.Single(i => i.IngredientName == "Flour").Quantity);
        }

        //   CreateAsync

        [Fact]
        public async Task CreateAsync_WithValidModel_SavesRecipeWithIngredients()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            var model = ValidModel(category.Id, flour.Id);
            model.Title = "  Pancakes  ";

            var id = await service.CreateAsync(model, author.Id);

            var saved = await context.Recipes
                .Include(r => r.RecipeIngredients)
                .SingleAsync(r => r.Id == id);

            Assert.Equal("Pancakes", saved.Title);
            Assert.Equal(author.Id, saved.AuthorId);
            Assert.Equal(category.Id, saved.CategoryId);
            Assert.Single(saved.RecipeIngredients);
            Assert.Equal(flour.Id, saved.RecipeIngredients.First().IngredientId);
        }

        [Fact]
        public async Task CreateAsync_WithUnknownCategory_ThrowsBusinessRuleException()
        {
            var author = await TestSeed.AddUserAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context);
            var model = ValidModel(categoryId: 999, ingredientId: flour.Id);

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(model, author.Id));
            Assert.Empty(context.Recipes);
        }

        [Fact]
        public async Task CreateAsync_WithoutIngredients_ThrowsBusinessRuleException()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var model = ValidModel(category.Id, ingredientId: 1);
            model.Ingredients.Clear();

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(model, author.Id));
        }

        [Fact]
        public async Task CreateAsync_WithDuplicateIngredient_ThrowsBusinessRuleException()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context);
            var model = ValidModel(category.Id, flour.Id);
            model.Ingredients.Add(new RecipeIngredientInputModel
            {
                IngredientId = flour.Id,
                Quantity = 50,
                Unit = MeasurementUnit.Gram
            });

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(model, author.Id));
        }

        [Fact]
        public async Task CreateAsync_WithUnknownIngredient_ThrowsBusinessRuleException()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var model = ValidModel(category.Id, ingredientId: 999);

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(model, author.Id));
        }

        [Theory]
        [InlineData("javascript:alert(1)")]
        [InlineData("not a url")]
        [InlineData("ftp://example.com/image.png")]
        public async Task CreateAsync_WithUnsafeImageUrl_ThrowsBusinessRuleException(string imageUrl)
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context);
            var model = ValidModel(category.Id, flour.Id);
            model.ImageUrl = imageUrl;

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(model, author.Id));
        }

        [Fact]
        public async Task CreateAsync_WithBlankImageUrl_StoresNull()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context);
            var model = ValidModel(category.Id, flour.Id);
            model.ImageUrl = "   ";

            var id = await service.CreateAsync(model, author.Id);

            var saved = await context.Recipes.SingleAsync(r => r.Id == id);
            Assert.Null(saved.ImageUrl);
        }

        [Fact]
        public async Task CreateAsync_WithNullModel_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!, "author-id"));
        }

        private static RecipeFormModel ValidModel(int categoryId, int ingredientId) => new()
        {
            Title = "Pancakes",
            Description = "Fluffy breakfast pancakes.",
            Instructions = "Mix everything and fry until golden on both sides.",
            PreparationTimeMinutes = 10,
            CookingTimeMinutes = 15,
            Servings = 4,
            Difficulty = Difficulty.Easy,
            CategoryId = categoryId,
            Ingredients =
        {
            new RecipeIngredientInputModel
            {
                IngredientId = ingredientId,
                Quantity = 200,
                Unit = MeasurementUnit.Gram
            }
        }
        };

        public void Dispose() => context.Dispose();
    }
}
