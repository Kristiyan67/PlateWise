using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Contracts
{
    public interface IRecipeService
    {
        Task<IReadOnlyList<RecipeCardModel>> GetLatestAsync(int count);

        Task<PaginatedResult<RecipeCardModel>> GetAllAsync(RecipeFilterModel filter);

        Task<RecipeDetailsModel?> GetDetailsAsync(int id);

        Task<int> CreateAsync(RecipeFormModel model, string authorId);

        Task<RecipeFormModel?> GetForEditAsync(int id, string userId, bool isAdmin);

        Task<bool> UpdateAsync(int id, RecipeFormModel model, string userId, bool isAdmin);

        Task<bool> DeleteAsync(int id, string userId, bool isAdmin);
    }
}
