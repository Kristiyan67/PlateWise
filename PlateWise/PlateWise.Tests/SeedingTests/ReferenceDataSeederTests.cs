using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Data.Seeding;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.SeedingTests
{
    public class ReferenceDataSeederTests : IDisposable
    {
        private readonly PlateWiseDbContext context = TestDbContextFactory.Create();

        [Fact]
        public async Task SeedAsync_OnEmptyDatabase_AddsCategoriesAndIngredients()
        {
            await ReferenceDataSeeder.SeedAsync(context);

            Assert.Equal(10, await context.Categories.CountAsync());
            Assert.True(await context.Ingredients.CountAsync() >= 30);
        }

        [Fact]
        public async Task SeedAsync_CalledTwice_DoesNotDuplicateData()
        {
            await ReferenceDataSeeder.SeedAsync(context);
            var categories = await context.Categories.CountAsync();
            var ingredients = await context.Ingredients.CountAsync();

            await ReferenceDataSeeder.SeedAsync(context);

            Assert.Equal(categories, await context.Categories.CountAsync());
            Assert.Equal(ingredients, await context.Ingredients.CountAsync());
        }

        [Fact]
        public async Task SeedAsync_UsesUniqueNames()
        {
            await ReferenceDataSeeder.SeedAsync(context);

            var categoryNames = await context.Categories.Select(c => c.Name).ToListAsync();
            var ingredientNames = await context.Ingredients.Select(i => i.Name).ToListAsync();

            Assert.Equal(categoryNames.Count, categoryNames.Distinct().Count());
            Assert.Equal(ingredientNames.Count, ingredientNames.Distinct().Count());
        }

        public void Dispose() => context.Dispose();
    }
}
