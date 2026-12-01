using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;

namespace PlateWise.Tests.Helpers
{
    public static class TestSeed
    {
        public static async Task<ApplicationUser> AddUserAsync(PlateWiseDbContext context, string displayName = "Chef Anna")
        {
            var user = new ApplicationUser
            {
                UserName = $"{displayName}@test.com",
                Email = $"{displayName}@test.com",
                DisplayName = displayName
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public static async Task<Category> AddCategoryAsync(PlateWiseDbContext context, string name = "Dinner")
        {
            var category = new Category { Name = name };

            context.Categories.Add(category);
            await context.SaveChangesAsync();
            return category;
        }

        public static async Task<Ingredient> AddIngredientAsync(PlateWiseDbContext context, string name = "Flour")
        {
            var ingredient = new Ingredient { Name = name, DefaultUnit = MeasurementUnit.Gram };

            context.Ingredients.Add(ingredient);
            await context.SaveChangesAsync();
            return ingredient;
        }

        public static async Task<Recipe> AddRecipeAsync(
            PlateWiseDbContext context,
            ApplicationUser author,
            Category category,
            string title = "Test recipe",
            DateTime? createdOn = null,
            Difficulty difficulty = Difficulty.Easy,
            int preparationMinutes = 10,
            int cookingMinutes = 20)
        {
            var recipe = new Recipe
            {
                Title = title,
                Description = "A tasty test recipe.",
                Instructions = "Mix everything and cook until done.",
                PreparationTimeMinutes = preparationMinutes,
                CookingTimeMinutes = cookingMinutes,
                Servings = 4,
                Difficulty = difficulty,
                CategoryId = category.Id,
                AuthorId = author.Id,
                CreatedOn = createdOn ?? DateTime.UtcNow
            };

            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
            return recipe;
        }

        public static async Task<Review> AddReviewAsync(
        PlateWiseDbContext context,
        Recipe recipe,
        ApplicationUser user,
        int rating = 5,
        string comment = "Really tasty!",
        DateTime? createdOn = null)
        {
            var review = new Review
            {
                RecipeId = recipe.Id,
                UserId = user.Id,
                Rating = rating,
                Comment = comment,
                CreatedOn = createdOn ?? DateTime.UtcNow
            };

            context.Reviews.Add(review);
            await context.SaveChangesAsync();
            return review;
        }
    }
}
