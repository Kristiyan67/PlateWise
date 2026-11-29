using PlateWise.Data;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Recipes;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Implementations
{
    public class RecipeService : IRecipeService
    {
        private readonly PlateWiseDbContext context;

        public RecipeService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<IReadOnlyList<RecipeCardModel>> GetLatestAsync(int count)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

            return await context.Recipes
                .AsNoTracking()
                .OrderByDescending(r => r.CreatedOn)
                .ThenByDescending(r => r.Id)
                .Take(count)
                .Select(r => new RecipeCardModel
                {
                    Id = r.Id,
                    Title = r.Title,
                    Description = r.Description,
                    ImageUrl = r.ImageUrl,
                    CategoryName = r.Category.Name,
                    AuthorName = r.Author.DisplayName,
                    Difficulty = r.Difficulty,
                    TotalTimeMinutes = r.PreparationTimeMinutes + r.CookingTimeMinutes,
                    ReviewsCount = r.Reviews.Count,
                    AverageRating = r.Reviews.Count == 0 ? 0 : r.Reviews.Average(x => x.Rating)
                })
                .ToListAsync();
        }

        public async Task<RecipeDetailsModel?> GetDetailsAsync(int id)
        {
            return await context.Recipes
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RecipeDetailsModel
                {
                    Id = r.Id,
                    Title = r.Title,
                    Description = r.Description,
                    Instructions = r.Instructions,
                    PreparationTimeMinutes = r.PreparationTimeMinutes,
                    CookingTimeMinutes = r.CookingTimeMinutes,
                    Servings = r.Servings,
                    Difficulty = r.Difficulty,
                    ImageUrl = r.ImageUrl,
                    CategoryId = r.CategoryId,
                    CategoryName = r.Category.Name,
                    AuthorId = r.AuthorId,
                    AuthorName = r.Author.DisplayName,
                    CreatedOn = r.CreatedOn,
                    ReviewsCount = r.Reviews.Count,
                    AverageRating = r.Reviews.Count == 0 ? 0 : r.Reviews.Average(x => x.Rating),
                    Ingredients = r.RecipeIngredients
                        .OrderBy(ri => ri.Ingredient.Name)
                        .Select(ri => new RecipeIngredientModel
                        {
                            IngredientId = ri.IngredientId,
                            IngredientName = ri.Ingredient.Name,
                            Quantity = ri.Quantity,
                            Unit = ri.Unit
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CreateAsync(RecipeFormModel model, string authorId)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentException.ThrowIfNullOrWhiteSpace(authorId);

            var categoryExists = await context.Categories
                .AnyAsync(c => c.Id == model.CategoryId && !c.IsDeleted);

            if (!categoryExists)
            {
                throw new BusinessRuleException("The selected category does not exist.");
            }

            await EnsureIngredientsAreValidAsync(model.Ingredients);

            var recipe = new Recipe
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Instructions = model.Instructions.Trim(),
                PreparationTimeMinutes = model.PreparationTimeMinutes,
                CookingTimeMinutes = model.CookingTimeMinutes,
                Servings = model.Servings,
                Difficulty = model.Difficulty,
                ImageUrl = NormalizeImageUrl(model.ImageUrl),
                CategoryId = model.CategoryId,
                AuthorId = authorId,
                RecipeIngredients = model.Ingredients
                    .Select(i => new RecipeIngredient
                    {
                        IngredientId = i.IngredientId,
                        Quantity = i.Quantity,
                        Unit = i.Unit
                    })
                    .ToList()
            };

            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();

            return recipe.Id;
        }

        private async Task EnsureIngredientsAreValidAsync(List<RecipeIngredientInputModel> ingredients)
        {
            if (ingredients.Count == 0)
            {
                throw new BusinessRuleException("A recipe needs at least one ingredient.");
            }

            var ids = ingredients.Select(i => i.IngredientId).ToList();

            if (ids.Distinct().Count() != ids.Count)
            {
                throw new BusinessRuleException("Each ingredient can be added only once.");
            }

            var existingCount = await context.Ingredients.CountAsync(i => ids.Contains(i.Id));

            if (existingCount != ids.Count)
            {
                throw new BusinessRuleException("One or more selected ingredients do not exist.");
            }
        }

        private static string? NormalizeImageUrl(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return null;
            }

            var trimmed = imageUrl.Trim();

            var isValid = Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

            if (!isValid)
            {
                throw new BusinessRuleException("The image URL must be a valid http or https address.");
            }

            return trimmed;
        }
    }
}
