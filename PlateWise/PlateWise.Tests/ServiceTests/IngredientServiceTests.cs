using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Data;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class IngredientServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context = TestDbContextFactory.Create();

        [Fact]
        public async Task GetAllAsync_ReturnsIngredientsSortedByName()
        {
            await TestSeed.AddIngredientAsync(context, "Sugar");
            await TestSeed.AddIngredientAsync(context, "Eggs");
            var service = new IngredientService(context);

            var result = await service.GetAllAsync();

            Assert.Equal(new[] { "Eggs", "Sugar" }, result.Select(i => i.Name));
        }

        [Fact]
        public async Task GetAllAsync_SkipsSoftDeletedIngredients()
        {
            var deleted = await TestSeed.AddIngredientAsync(context, "Discontinued");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();
            await TestSeed.AddIngredientAsync(context, "Butter");
            var service = new IngredientService(context);

            var result = await service.GetAllAsync();

            Assert.Single(result);
            Assert.Equal("Butter", result[0].Name);
        }

        public void Dispose() => context.Dispose();
    }
}
