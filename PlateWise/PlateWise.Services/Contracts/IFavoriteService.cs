using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Contracts
{
    public interface IFavoriteService
    {
        Task<bool> ToggleAsync(int recipeId, string userId);

        Task<bool> IsFavoriteAsync(int recipeId, string userId);

        Task<PaginatedResult<RecipeCardModel>> GetUserFavoritesAsync(string userId, int page, int pageSize);
    }
}
