using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Admin;

namespace PlateWise.Services.Implementations
{
    public class AdminCategoryService : IAdminCategoryService
    {
        private readonly PlateWiseDbContext context;

        public AdminCategoryService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<IReadOnlyList<AdminCategoryModel>> GetAllAsync()
        {
            return await context.Categories
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.Name)
                .Select(c => new AdminCategoryModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    RecipesCount = c.Recipes.Count
                })
                .ToListAsync();
        }

        public async Task<CategoryFormModel?> GetForEditAsync(int id)
        {
            return await context.Categories
                .AsNoTracking()
                .Where(c => c.Id == id && !c.IsDeleted)
                .Select(c => new CategoryFormModel { Name = c.Name, Description = c.Description })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CreateAsync(CategoryFormModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            var name = model.Name.Trim();
            await EnsureNameIsUniqueAsync(name, exceptId: 0);

            var category = new Category
            {
                Name = name,
                Description = NormalizeDescription(model.Description)
            };

            context.Categories.Add(category);
            await SaveAsync();

            return category.Id;
        }

        public async Task<bool> UpdateAsync(int id, CategoryFormModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (category == null)
            {
                return false;
            }

            var name = model.Name.Trim();
            await EnsureNameIsUniqueAsync(name, exceptId: id);

            category.Name = name;
            category.Description = NormalizeDescription(model.Description);

            await SaveAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (category == null)
            {
                return false;
            }

            var isUsed = await context.Recipes
                .IgnoreQueryFilters()
                .AnyAsync(r => r.CategoryId == id);

            if (isUsed)
            {
                throw new BusinessRuleException(
                    "This category is used by recipes (including deleted ones) and can't be removed.");
            }

            context.Categories.Remove(category);
            await context.SaveChangesAsync();
            return true;
        }

        private async Task EnsureNameIsUniqueAsync(string name, int exceptId)
        {
            var exists = await context.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId);

            if (exists)
            {
                throw new BusinessRuleException("A category with this name already exists.");
            }
        }

        private static string? NormalizeDescription(string? description) =>
            string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        private async Task SaveAsync()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new BusinessRuleException("A category with this name already exists.");
            }
        }
    }
}
