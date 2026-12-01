using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Implementations
{
    public class FavoriteService : IFavoriteService
    {
        private readonly PlateWiseDbContext context;

        public FavoriteService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<bool> ToggleAsync(int recipeId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var favorite = await context.Favorites
                .FirstOrDefaultAsync(f => f.RecipeId == recipeId && f.UserId == userId);

            if (favorite != null)
            {
                context.Favorites.Remove(favorite);
                await context.SaveChangesAsync();
                return false;
            }

            var recipeExists = await context.Recipes.AnyAsync(r => r.Id == recipeId);

            if (!recipeExists)
            {
                throw new BusinessRuleException("The recipe does not exist.");
            }

            context.Favorites.Add(new Favorite { RecipeId = recipeId, UserId = userId });
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> IsFavoriteAsync(int recipeId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            return await context.Favorites.AnyAsync(f => f.RecipeId == recipeId && f.UserId == userId);
        }

        public async Task<PaginatedResult<RecipeCardModel>> GetUserFavoritesAsync(string userId, int page, int pageSize)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            pageSize = Math.Clamp(pageSize, 1, ValidationConstants.Paging.MaxPageSize);

            var query = context.Favorites
                .AsNoTracking()
                .Where(f => f.UserId == userId);

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderByDescending(f => f.AddedOn)
                .ThenByDescending(f => f.RecipeId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(f => f.Recipe)
                .Select(RecipeProjections.Card)
                .ToListAsync();

            return new PaginatedResult<RecipeCardModel>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
