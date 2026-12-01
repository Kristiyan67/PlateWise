using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class FavoriteServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly FavoriteService service;

        public FavoriteServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new FavoriteService(context);
        }

        [Fact]
        public async Task ToggleAsync_FirstCall_AddsFavoriteAndReturnsTrue()
        {
            var (user, recipe) = await SeedAsync();

            var result = await service.ToggleAsync(recipe.Id, user.Id);

            Assert.True(result);
            Assert.Single(context.Favorites);
        }

        [Fact]
        public async Task ToggleAsync_SecondCall_RemovesFavoriteAndReturnsFalse()
        {
            var (user, recipe) = await SeedAsync();
            await service.ToggleAsync(recipe.Id, user.Id);

            var result = await service.ToggleAsync(recipe.Id, user.Id);

            Assert.False(result);
            Assert.Empty(context.Favorites);
        }

        [Fact]
        public async Task ToggleAsync_ForMissingRecipe_ThrowsBusinessRuleException()
        {
            var user = await TestSeed.AddUserAsync(context);

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.ToggleAsync(999, user.Id));
        }

        [Fact]
        public async Task ToggleAsync_ForDeletedRecipe_ThrowsBusinessRuleException()
        {
            var (user, recipe) = await SeedAsync();
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.ToggleAsync(recipe.Id, user.Id));
        }

        [Fact]
        public async Task ToggleAsync_DoesNotAffectOtherUsers()
        {
            var (user, recipe) = await SeedAsync();
            var other = await TestSeed.AddUserAsync(context, "Other");
            await service.ToggleAsync(recipe.Id, other.Id);

            await service.ToggleAsync(recipe.Id, user.Id);
            await service.ToggleAsync(recipe.Id, user.Id);

            Assert.True(await service.IsFavoriteAsync(recipe.Id, other.Id));
            Assert.False(await service.IsFavoriteAsync(recipe.Id, user.Id));
        }

        [Fact]
        public async Task GetUserFavoritesAsync_ReturnsOnlyOwnFavoritesNewestFirst()
        {
            var user = await TestSeed.AddUserAsync(context, "Fan");
            var other = await TestSeed.AddUserAsync(context, "Other");
            var category = await TestSeed.AddCategoryAsync(context);
            var first = await TestSeed.AddRecipeAsync(context, other, category, "First saved");
            var second = await TestSeed.AddRecipeAsync(context, other, category, "Second saved");
            var notSaved = await TestSeed.AddRecipeAsync(context, other, category, "Not saved");
            var now = DateTime.UtcNow;

            context.Favorites.AddRange(
                new Favorite { UserId = user.Id, RecipeId = first.Id, AddedOn = now.AddDays(-1) },
                new Favorite { UserId = user.Id, RecipeId = second.Id, AddedOn = now },
                new Favorite { UserId = other.Id, RecipeId = notSaved.Id, AddedOn = now });
            await context.SaveChangesAsync();

            var result = await service.GetUserFavoritesAsync(user.Id, page: 1, pageSize: 10);

            Assert.Equal(new[] { "Second saved", "First saved" }, result.Items.Select(r => r.Title));
            Assert.Equal(2, result.TotalCount);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_ExcludesDeletedRecipes()
        {
            var (user, recipe) = await SeedAsync();
            await service.ToggleAsync(recipe.Id, user.Id);
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetUserFavoritesAsync(user.Id, 1, 10);

            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalCount);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_PaginatesAndClampsPage()
        {
            var user = await TestSeed.AddUserAsync(context, "Fan");
            var category = await TestSeed.AddCategoryAsync(context);

            for (var i = 1; i <= 3; i++)
            {
                var recipe = await TestSeed.AddRecipeAsync(context, user, category, $"Recipe {i}");
                await service.ToggleAsync(recipe.Id, user.Id);
            }

            var result = await service.GetUserFavoritesAsync(user.Id, page: 99, pageSize: 2);

            Assert.Equal(2, result.Page);
            Assert.Single(result.Items);
            Assert.Equal(2, result.TotalPages);
        }

        private async Task<(ApplicationUser User, Recipe Recipe)> SeedAsync()
        {
            var user = await TestSeed.AddUserAsync(context, "Fan");
            var author = await TestSeed.AddUserAsync(context, "Author");
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category);
            return (user, recipe);
        }

        public void Dispose() => context.Dispose();
    }
}
