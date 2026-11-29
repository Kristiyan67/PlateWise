using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Data;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class CategoryServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context = TestDbContextFactory.Create();

        [Fact]
        public async Task GetAllAsync_ReturnsCategoriesSortedByName()
        {
            await TestSeed.AddCategoryAsync(context, "Dessert");
            await TestSeed.AddCategoryAsync(context, "Breakfast");
            var service = new CategoryService(context);

            var result = await service.GetAllAsync();

            Assert.Equal(new[] { "Breakfast", "Dessert" }, result.Select(c => c.Name));
        }

        [Fact]
        public async Task GetAllAsync_SkipsDeletedCategories()
        {
            var deleted = await TestSeed.AddCategoryAsync(context, "Old category");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();
            await TestSeed.AddCategoryAsync(context, "Soup");
            var service = new CategoryService(context);

            var result = await service.GetAllAsync();

            Assert.Single(result);
            Assert.Equal("Soup", result[0].Name);
        }

        public void Dispose() => context.Dispose();
    }
}
