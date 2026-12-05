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
    public class SampleDataSeederTests : IDisposable
    {
        private const string AuthorEmail = "Admin@test.com";

        private readonly PlateWiseDbContext context = TestDbContextFactory.Create();

        [Fact]
        public async Task SeedAsync_CreatesRecipesWithIngredientsForTheAuthor()
        {
            await ReferenceDataSeeder.SeedAsync(context);
            var author = await TestSeed.AddUserAsync(context, "Admin");

            await SampleDataSeeder.SeedAsync(context, AuthorEmail);

            var recipes = await context.Recipes.Include(r => r.RecipeIngredients).ToListAsync();
            Assert.Equal(6, recipes.Count);
            Assert.All(recipes, r =>
            {
                Assert.Equal(author.Id, r.AuthorId);
                Assert.True(r.RecipeIngredients.Count >= 4);
            });
        }

        [Fact]
        public async Task SeedAsync_WhenRecipesAlreadyExist_DoesNothing()
        {
            await ReferenceDataSeeder.SeedAsync(context);
            var author = await TestSeed.AddUserAsync(context, "Admin");
            var category = await context.Categories.FirstAsync();
            await TestSeed.AddRecipeAsync(context, author, category, "My own recipe");

            await SampleDataSeeder.SeedAsync(context, AuthorEmail);

            Assert.Equal(1, await context.Recipes.CountAsync());
        }

        [Fact]
        public async Task SeedAsync_CalledTwice_DoesNotDuplicate()
        {
            await ReferenceDataSeeder.SeedAsync(context);
            await TestSeed.AddUserAsync(context, "Admin");

            await SampleDataSeeder.SeedAsync(context, AuthorEmail);
            await SampleDataSeeder.SeedAsync(context, AuthorEmail);

            Assert.Equal(6, await context.Recipes.CountAsync());
        }

        [Fact]
        public async Task SeedAsync_WhenTheAuthorDoesNotExist_DoesNothing()
        {
            await ReferenceDataSeeder.SeedAsync(context);

            await SampleDataSeeder.SeedAsync(context, "nobody@test.com");

            Assert.Empty(context.Recipes);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SeedAsync_WithoutAuthorEmail_DoesNothing(string? email)
        {
            await ReferenceDataSeeder.SeedAsync(context);
            await TestSeed.AddUserAsync(context, "Admin");

            await SampleDataSeeder.SeedAsync(context, email);

            Assert.Empty(context.Recipes);
        }

        [Fact]
        public async Task SeedAsync_WithoutReferenceData_SkipsRecipesInsteadOfFailing()
        {
            await TestSeed.AddUserAsync(context, "Admin");

            await SampleDataSeeder.SeedAsync(context, AuthorEmail);

            Assert.Empty(context.Recipes);
        }

        public void Dispose() => context.Dispose();
    }
}
