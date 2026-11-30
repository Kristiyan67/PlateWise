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
    public class RecipeServiceEditDeleteTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly RecipeService service;

        public RecipeServiceEditDeleteTests()
        {
            context = TestDbContextFactory.Create();
            service = new RecipeService(context);
        }

        //  GetForEditAsync

        [Fact]
        public async Task GetForEditAsync_ForAuthor_ReturnsFormWithIngredients()
        {
            var (author, _, recipe, flour, _) = await SeedRecipeWithIngredientsAsync();

            var form = await service.GetForEditAsync(recipe.Id, author.Id, isAdmin: false);

            Assert.NotNull(form);
            Assert.Equal("Original", form.Title);
            Assert.Equal(2, form.Ingredients.Count);
            Assert.Equal(200m, form.Ingredients.Single(i => i.IngredientId == flour.Id).Quantity);
        }

        [Fact]
        public async Task GetForEditAsync_ForAnotherUser_ThrowsForbidden()
        {
            var (_, _, recipe, _, _) = await SeedRecipeWithIngredientsAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            await Assert.ThrowsAsync<ForbiddenOperationException>(
                () => service.GetForEditAsync(recipe.Id, stranger.Id, isAdmin: false));
        }

        [Fact]
        public async Task GetForEditAsync_ForAdministrator_ReturnsForm()
        {
            var (_, _, recipe, _, _) = await SeedRecipeWithIngredientsAsync();
            var admin = await TestSeed.AddUserAsync(context, "Admin");

            var form = await service.GetForEditAsync(recipe.Id, admin.Id, isAdmin: true);

            Assert.NotNull(form);
        }

        [Fact]
        public async Task GetForEditAsync_WithMissingId_ReturnsNull()
        {
            var result = await service.GetForEditAsync(999, "someone", isAdmin: false);

            Assert.Null(result);
        }

        //  UpdateAsync 

        [Fact]
        public async Task UpdateAsync_ChangesFieldsAndSyncsIngredients()
        {
            var (author, category, recipe, flour, _) = await SeedRecipeWithIngredientsAsync();
            var butter = await TestSeed.AddIngredientAsync(context, "Butter");
            var form = FormFor(category.Id, (flour.Id, 300m), (butter.Id, 50m));
            form.Title = "  Updated title  ";

            var updated = await service.UpdateAsync(recipe.Id, form, author.Id, isAdmin: false);

            Assert.True(updated);

            var saved = await context.Recipes.SingleAsync(r => r.Id == recipe.Id);
            Assert.Equal("Updated title", saved.Title);

            var ingredients = await context.RecipeIngredients
                .Where(ri => ri.RecipeId == recipe.Id)
                .ToListAsync();

            Assert.Equal(2, ingredients.Count);
            Assert.Equal(300m, ingredients.Single(i => i.IngredientId == flour.Id).Quantity);
            Assert.Contains(ingredients, i => i.IngredientId == butter.Id);
        }

        [Fact]
        public async Task UpdateAsync_ForAnotherUser_ThrowsForbiddenAndChangesNothing()
        {
            var (_, category, recipe, flour, _) = await SeedRecipeWithIngredientsAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");
            var form = FormFor(category.Id, (flour.Id, 1m));

            await Assert.ThrowsAsync<ForbiddenOperationException>(
                () => service.UpdateAsync(recipe.Id, form, stranger.Id, isAdmin: false));

            var saved = await context.Recipes.SingleAsync(r => r.Id == recipe.Id);
            Assert.Equal("Original", saved.Title);
        }

        [Fact]
        public async Task UpdateAsync_ForAdministrator_Succeeds()
        {
            var (_, category, recipe, flour, _) = await SeedRecipeWithIngredientsAsync();
            var admin = await TestSeed.AddUserAsync(context, "Admin");
            var form = FormFor(category.Id, (flour.Id, 100m));

            var updated = await service.UpdateAsync(recipe.Id, form, admin.Id, isAdmin: true);

            Assert.True(updated);
        }

        [Fact]
        public async Task UpdateAsync_WithMissingRecipe_ReturnsFalse()
        {
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context);

            var updated = await service.UpdateAsync(999, FormFor(category.Id, (flour.Id, 1m)), "user", isAdmin: false);

            Assert.False(updated);
        }

        [Fact]
        public async Task UpdateAsync_WithUnknownCategory_ThrowsBusinessRuleException()
        {
            var (author, _, recipe, flour, _) = await SeedRecipeWithIngredientsAsync();
            var form = FormFor(categoryId: 999, (flour.Id, 1m));

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.UpdateAsync(recipe.Id, form, author.Id, isAdmin: false));
        }

        //  DeleteAsync 

        [Fact]
        public async Task DeleteAsync_ByAuthor_SoftDeletesRecipe()
        {
            var (author, _, recipe, _, _) = await SeedRecipeWithIngredientsAsync();

            var deleted = await service.DeleteAsync(recipe.Id, author.Id, isAdmin: false);

            Assert.True(deleted);
            Assert.Empty(context.Recipes);
            var stored = await context.Recipes.IgnoreQueryFilters().SingleAsync(r => r.Id == recipe.Id);
            Assert.True(stored.IsDeleted);
        }

        [Fact]
        public async Task DeleteAsync_ByAnotherUser_ThrowsForbiddenAndKeepsRecipe()
        {
            var (_, _, recipe, _, _) = await SeedRecipeWithIngredientsAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            await Assert.ThrowsAsync<ForbiddenOperationException>(
                () => service.DeleteAsync(recipe.Id, stranger.Id, isAdmin: false));

            Assert.Single(context.Recipes);
        }

        [Fact]
        public async Task DeleteAsync_ByAdministrator_Succeeds()
        {
            var (_, _, recipe, _, _) = await SeedRecipeWithIngredientsAsync();
            var admin = await TestSeed.AddUserAsync(context, "Admin");

            var deleted = await service.DeleteAsync(recipe.Id, admin.Id, isAdmin: true);

            Assert.True(deleted);
        }

        [Fact]
        public async Task DeleteAsync_WithMissingId_ReturnsFalse()
        {
            var deleted = await service.DeleteAsync(999, "user", isAdmin: false);

            Assert.False(deleted);
        }

        //  helpers 

        private async Task<(ApplicationUser Author, Category Category, Recipe Recipe, Ingredient Flour, Ingredient Eggs)>
            SeedRecipeWithIngredientsAsync()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context);
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            var eggs = await TestSeed.AddIngredientAsync(context, "Eggs");
            var recipe = await TestSeed.AddRecipeAsync(context, author, category, "Original");

            context.RecipeIngredients.AddRange(
                new RecipeIngredient { RecipeId = recipe.Id, IngredientId = flour.Id, Quantity = 200, Unit = MeasurementUnit.Gram },
                new RecipeIngredient { RecipeId = recipe.Id, IngredientId = eggs.Id, Quantity = 2, Unit = MeasurementUnit.Piece });
            await context.SaveChangesAsync();

            return (author, category, recipe, flour, eggs);
        }

        private static RecipeFormModel FormFor(int categoryId, params (int IngredientId, decimal Quantity)[] ingredients) => new()
        {
            Title = "Updated title",
            Description = "An updated description.",
            Instructions = "Updated instructions that are long enough.",
            PreparationTimeMinutes = 5,
            CookingTimeMinutes = 5,
            Servings = 2,
            Difficulty = Difficulty.Medium,
            CategoryId = categoryId,
            Ingredients = ingredients
                .Select(i => new RecipeIngredientInputModel
                {
                    IngredientId = i.IngredientId,
                    Quantity = i.Quantity,
                    Unit = MeasurementUnit.Gram
                })
                .ToList()
        };

        public void Dispose() => context.Dispose();
    }
}
