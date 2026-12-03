using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Services.Models.Admin;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class AdminCategoryServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly AdminCategoryService service;

        public AdminCategoryServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new AdminCategoryService(context);
        }

        //  GetAllAsync / GetForEditAsync

        [Fact]
        public async Task GetAllAsync_ReturnsSortedCategoriesWithActiveRecipeCounts()
        {
            var author = await TestSeed.AddUserAsync(context);
            var soup = await TestSeed.AddCategoryAsync(context, "Soup");
            await TestSeed.AddCategoryAsync(context, "Breakfast");
            await TestSeed.AddRecipeAsync(context, author, soup, "Tarator");
            var deleted = await TestSeed.AddRecipeAsync(context, author, soup, "Old soup");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetAllAsync();

            Assert.Equal(new[] { "Breakfast", "Soup" }, result.Select(c => c.Name));
            Assert.Equal(1, result.Single(c => c.Name == "Soup").RecipesCount);
            Assert.Equal(0, result.Single(c => c.Name == "Breakfast").RecipesCount);
        }

        [Fact]
        public async Task GetForEditAsync_ReturnsFormOrNull()
        {
            var category = await TestSeed.AddCategoryAsync(context, "Dessert");
            category.Description = "Sweet things";
            await context.SaveChangesAsync();

            var found = await service.GetForEditAsync(category.Id);
            var missing = await service.GetForEditAsync(999);

            Assert.NotNull(found);
            Assert.Equal("Dessert", found.Name);
            Assert.Equal("Sweet things", found.Description);
            Assert.Null(missing);
        }

        //  CreateAsync

        [Fact]
        public async Task CreateAsync_SavesTrimmedNameAndDescription()
        {
            var id = await service.CreateAsync(new CategoryFormModel { Name = "  Pizza  ", Description = "  Round  " });

            var saved = await context.Categories.SingleAsync(c => c.Id == id);
            Assert.Equal("Pizza", saved.Name);
            Assert.Equal("Round", saved.Description);
        }

        [Fact]
        public async Task CreateAsync_WithBlankDescription_StoresNull()
        {
            var id = await service.CreateAsync(new CategoryFormModel { Name = "Pizza", Description = "   " });

            var saved = await context.Categories.SingleAsync(c => c.Id == id);
            Assert.Null(saved.Description);
        }

        [Fact]
        public async Task CreateAsync_WithExistingName_ThrowsBusinessRuleException()
        {
            await TestSeed.AddCategoryAsync(context, "Pizza");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.CreateAsync(new CategoryFormModel { Name = " Pizza " }));

            Assert.Single(context.Categories);
        }

        [Fact]
        public async Task CreateAsync_WithNullModel_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!));
        }

        //  UpdateAsync

        [Fact]
        public async Task UpdateAsync_ChangesNameAndDescription()
        {
            var category = await TestSeed.AddCategoryAsync(context, "Old name");

            var updated = await service.UpdateAsync(category.Id, new CategoryFormModel { Name = "New name", Description = "New text" });

            Assert.True(updated);
            var saved = await context.Categories.SingleAsync();
            Assert.Equal("New name", saved.Name);
            Assert.Equal("New text", saved.Description);
        }

        [Fact]
        public async Task UpdateAsync_KeepingOwnName_Succeeds()
        {
            var category = await TestSeed.AddCategoryAsync(context, "Same");

            var updated = await service.UpdateAsync(category.Id, new CategoryFormModel { Name = "Same", Description = "Only text changed" });

            Assert.True(updated);
        }

        [Fact]
        public async Task UpdateAsync_WithNameOfAnotherCategory_ThrowsBusinessRuleException()
        {
            await TestSeed.AddCategoryAsync(context, "Taken");
            var other = await TestSeed.AddCategoryAsync(context, "Other");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.UpdateAsync(other.Id, new CategoryFormModel { Name = "Taken" }));

            Assert.Equal("Other", (await context.Categories.SingleAsync(c => c.Id == other.Id)).Name);
        }

        [Fact]
        public async Task UpdateAsync_WithMissingCategory_ReturnsFalse()
        {
            Assert.False(await service.UpdateAsync(999, new CategoryFormModel { Name = "Whatever" }));
        }

        //  DeleteAsync

        [Fact]
        public async Task DeleteAsync_UnusedCategory_RemovesIt()
        {
            var category = await TestSeed.AddCategoryAsync(context, "Unused");

            var deleted = await service.DeleteAsync(category.Id);

            Assert.True(deleted);
            Assert.Empty(context.Categories);
        }

        [Fact]
        public async Task DeleteAsync_CategoryWithRecipes_ThrowsBusinessRuleException()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context, "Used");
            await TestSeed.AddRecipeAsync(context, author, category);

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(category.Id));

            Assert.Single(context.Categories);
        }

        [Fact]
        public async Task DeleteAsync_CategoryWithOnlySoftDeletedRecipes_StillThrows()
        {
            var author = await TestSeed.AddUserAsync(context);
            var category = await TestSeed.AddCategoryAsync(context, "Used");
            var recipe = await TestSeed.AddRecipeAsync(context, author, category);
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(category.Id));
        }

        [Fact]
        public async Task DeleteAsync_WithMissingCategory_ReturnsFalse()
        {
            Assert.False(await service.DeleteAsync(999));
        }

        public void Dispose() => context.Dispose();
    }
}
