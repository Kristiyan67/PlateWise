using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Implementations
{
    public class RecipeService : IRecipeService
    {
        private static readonly Expression<Func<Recipe, RecipeCardModel>> CardProjection = r => new RecipeCardModel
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
        };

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
                .Select(CardProjection)
                .ToListAsync();
        }

        public async Task<PaginatedResult<RecipeCardModel>> GetAllAsync(RecipeFilterModel filter)
        {
            ArgumentNullException.ThrowIfNull(filter);

            var pageSize = Math.Clamp(filter.PageSize, 1, ValidationConstants.Paging.MaxPageSize);

            var query = context.Recipes.AsNoTracking().AsQueryable();

            var search = filter.Search?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                // The search text becomes a SQL parameter, so it can't inject SQL
                query = query.Where(r =>
                    r.Title.Contains(search)
                    || r.Description.Contains(search)
                    || r.RecipeIngredients.Any(ri => ri.Ingredient.Name.Contains(search)));
            }

            if (filter.CategoryId.HasValue)
            {
                query = query.Where(r => r.CategoryId == filter.CategoryId.Value);
            }

            if (filter.Difficulty.HasValue)
            {
                query = query.Where(r => r.Difficulty == filter.Difficulty.Value);
            }

            if (filter.MaxMinutes.HasValue)
            {
                query = query.Where(r => r.PreparationTimeMinutes + r.CookingTimeMinutes <= filter.MaxMinutes.Value);
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            var page = Math.Clamp(filter.Page, 1, totalPages);

            var items = await ApplySorting(query, filter.Sort)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(CardProjection)
                .ToListAsync();

            return new PaginatedResult<RecipeCardModel>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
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

            await EnsureCategoryExistsAsync(model.CategoryId);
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

        // Every ordering ends with Id so pages never overlap or skip rows
        private static IQueryable<Recipe> ApplySorting(IQueryable<Recipe> query, RecipeSorting sorting) => sorting switch
        {
            RecipeSorting.Oldest => query.OrderBy(r => r.CreatedOn).ThenBy(r => r.Id),
            RecipeSorting.TitleAscending => query.OrderBy(r => r.Title).ThenBy(r => r.Id),
            RecipeSorting.BestRated => query
                .OrderByDescending(r => r.Reviews.Count == 0 ? 0 : r.Reviews.Average(x => x.Rating))
                .ThenByDescending(r => r.Id),
            RecipeSorting.Quickest => query
                .OrderBy(r => r.PreparationTimeMinutes + r.CookingTimeMinutes)
                .ThenBy(r => r.Id),
            _ => query.OrderByDescending(r => r.CreatedOn).ThenByDescending(r => r.Id)
        };

        private async Task EnsureCategoryExistsAsync(int categoryId)
        {
            var exists = await context.Categories.AnyAsync(c => c.Id == categoryId && !c.IsDeleted);

            if (!exists)
            {
                throw new BusinessRuleException("The selected category does not exist.");
            }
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