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

        public static async Task<MealPlan> AddMealPlanAsync(
        PlateWiseDbContext context,
        ApplicationUser user,
        string name = "Week plan",
        DateOnly? startDate = null)
        {
            var plan = new MealPlan
            {
                Name = name,
                UserId = user.Id,
                StartDate = startDate ?? new DateOnly(2026, 12, 7)
            };

            context.MealPlans.Add(plan);
            await context.SaveChangesAsync();
            return plan;
        }

        public static async Task<MealPlanEntry> AddEntryAsync(
            PlateWiseDbContext context,
            MealPlan plan,
            Recipe recipe,
            DateOnly? date = null,
            MealType mealType = MealType.Dinner,
            int servings = 4)
        {
            var entry = new MealPlanEntry
            {
                MealPlanId = plan.Id,
                RecipeId = recipe.Id,
                Date = date ?? plan.StartDate,
                MealType = mealType,
                Servings = servings
            };

            context.MealPlanEntries.Add(entry);
            await context.SaveChangesAsync();
            return entry;
        }

        public static async Task<RecipeIngredient> AddRecipeIngredientAsync(
            PlateWiseDbContext context,
            Recipe recipe,
            Ingredient ingredient,
            decimal quantity,
            MeasurementUnit unit = MeasurementUnit.Gram)
        {
            var line = new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = ingredient.Id,
                Quantity = quantity,
                Unit = unit
            };

            context.RecipeIngredients.Add(line);
            await context.SaveChangesAsync();
            return line;
        }
    }
}
