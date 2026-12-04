using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class NotificationServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly NotificationService service;

        public NotificationServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new NotificationService(context);
        }

        //  reviews

        [Fact]
        public async Task BuildForReviewAsync_AddressesTheAuthorAndDescribesTheReview()
        {
            var (author, recipe) = await SeedRecipeAsync("Pancakes");
            var reviewer = await TestSeed.AddUserAsync(context, "Boris");

            var result = await service.BuildForReviewAsync(recipe.Id, reviewer.Id, 4);

            Assert.NotNull(result);
            Assert.Equal(author.Id, result.RecipientId);
            Assert.Equal(recipe.Id, result.RecipeId);
            Assert.Contains("Boris", result.Message);
            Assert.Contains("Pancakes", result.Message);
            Assert.Contains("4/5", result.Message);
        }

        [Fact]
        public async Task BuildForReviewAsync_ForTheAuthorThemselves_ReturnsNull()
        {
            var (author, recipe) = await SeedRecipeAsync();

            Assert.Null(await service.BuildForReviewAsync(recipe.Id, author.Id, 5));
        }

        [Fact]
        public async Task BuildForReviewAsync_ForMissingRecipe_ReturnsNull()
        {
            var reviewer = await TestSeed.AddUserAsync(context, "Boris");

            Assert.Null(await service.BuildForReviewAsync(999, reviewer.Id, 5));
        }

        [Fact]
        public async Task BuildForReviewAsync_ForDeletedRecipe_ReturnsNull()
        {
            var (_, recipe) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Boris");
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            Assert.Null(await service.BuildForReviewAsync(recipe.Id, reviewer.Id, 5));
        }

        [Fact]
        public async Task BuildForReviewAsync_WithUnknownReviewer_UsesAGenericName()
        {
            var (_, recipe) = await SeedRecipeAsync();

            var result = await service.BuildForReviewAsync(recipe.Id, "ghost", 3);

            Assert.NotNull(result);
            Assert.Contains("Someone", result.Message);
        }

        //  favorites

        [Fact]
        public async Task BuildForFavoriteAsync_AddressesTheAuthor()
        {
            var (author, recipe) = await SeedRecipeAsync("Banitsa");
            var fan = await TestSeed.AddUserAsync(context, "Anna");

            var result = await service.BuildForFavoriteAsync(recipe.Id, fan.Id);

            Assert.NotNull(result);
            Assert.Equal(author.Id, result.RecipientId);
            Assert.Contains("Anna", result.Message);
            Assert.Contains("Banitsa", result.Message);
        }

        [Fact]
        public async Task BuildForFavoriteAsync_ForOwnRecipe_ReturnsNull()
        {
            var (author, recipe) = await SeedRecipeAsync();

            Assert.Null(await service.BuildForFavoriteAsync(recipe.Id, author.Id));
        }

        [Fact]
        public async Task BuildForFavoriteAsync_ForMissingRecipe_ReturnsNull()
        {
            var fan = await TestSeed.AddUserAsync(context, "Anna");

            Assert.Null(await service.BuildForFavoriteAsync(999, fan.Id));
        }

        private async Task<(ApplicationUser Author, Recipe Recipe)> SeedRecipeAsync(string title = "Test recipe")
        {
            var author = await TestSeed.AddUserAsync(context, "Author");
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category, title);
            return (author, recipe);
        }

        public void Dispose() => context.Dispose();
    }
}
