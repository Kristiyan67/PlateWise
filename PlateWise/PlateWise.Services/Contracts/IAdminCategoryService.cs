using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Admin;

namespace PlateWise.Services.Contracts
{
    public interface IAdminCategoryService
    {
        Task<IReadOnlyList<AdminCategoryModel>> GetAllAsync();

        Task<CategoryFormModel?> GetForEditAsync(int id);

        Task<int> CreateAsync(CategoryFormModel model);

        Task<bool> UpdateAsync(int id, CategoryFormModel model);

        Task<bool> DeleteAsync(int id);
    }
}
