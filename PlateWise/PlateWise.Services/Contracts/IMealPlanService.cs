using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.MealPlans;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Contracts
{
    public interface IMealPlanService
    {
        Task<IReadOnlyList<MealPlanSummaryModel>> GetUserPlansAsync(string userId);

        Task<MealPlanDetailsModel?> GetDetailsAsync(int planId, string userId);

        Task<int> CreateAsync(string userId, MealPlanFormModel model);

        Task<bool> DeleteAsync(int planId, string userId);

        Task<bool> AddEntryAsync(int planId, string userId, MealPlanEntryFormModel model);

        Task<bool> RemoveEntryAsync(int planId, int entryId, string userId);

        Task<IReadOnlyList<LookupItemModel>> GetRecipeOptionsAsync();

        Task<ShoppingListModel?> GetShoppingListAsync(int planId, string userId);
    }
}
