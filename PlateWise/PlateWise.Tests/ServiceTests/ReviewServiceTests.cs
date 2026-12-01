using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Services.Models.Reviews;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class ReviewServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly ReviewService service;

        public ReviewServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new ReviewService(context);
        }

        //  CreateAsync

        [Fact]
        public async Task CreateAsync_WithValidModel_SavesTrimmedReview()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");

            var id = await service.CreateAsync(recipe.Id, reviewer.Id,
                new ReviewFormModel { Rating = 4, Comment = "  Very good!  " });

            var saved = await context.Reviews.SingleAsync(r => r.Id == id);
            Assert.Equal(4, saved.Rating);
            Assert.Equal("Very good!", saved.Comment);
            Assert.Equal(reviewer.Id, saved.UserId);
            Assert.Equal(recipe.Id, saved.RecipeId);
        }

        [Fact]
        public async Task CreateAsync_ForMissingRecipe_ThrowsBusinessRuleException()
        {
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.CreateAsync(999, reviewer.Id, ValidForm()));
        }

        [Fact]
        public async Task CreateAsync_ForOwnRecipe_ThrowsBusinessRuleException()
        {
            var (recipe, author) = await SeedRecipeAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.CreateAsync(recipe.Id, author.Id, ValidForm()));

            Assert.Empty(context.Reviews);
        }

        [Fact]
        public async Task CreateAsync_WhenAlreadyReviewed_ThrowsBusinessRuleException()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            await TestSeed.AddReviewAsync(context, recipe, reviewer);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.CreateAsync(recipe.Id, reviewer.Id, ValidForm()));

            Assert.Single(context.Reviews);
        }

        [Fact]
        public async Task CreateAsync_AfterDeletingEarlierReview_Succeeds()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var old = await TestSeed.AddReviewAsync(context, recipe, reviewer);
            old.IsDeleted = true;
            await context.SaveChangesAsync();

            var id = await service.CreateAsync(recipe.Id, reviewer.Id, ValidForm());

            Assert.True(id > 0);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        [InlineData(-1)]
        public async Task CreateAsync_WithRatingOutOfRange_ThrowsBusinessRuleException(int rating)
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.CreateAsync(recipe.Id, reviewer.Id,
                    new ReviewFormModel { Rating = rating, Comment = "Some comment" }));
        }

        [Fact]
        public async Task CreateAsync_WithNullModel_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(1, "user", null!));
        }

        //  GetForRecipeAsync / HasUserReviewedAsync

        [Fact]
        public async Task GetForRecipeAsync_ReturnsNewestFirstWithAuthorName()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var anna = await TestSeed.AddUserAsync(context, "Anna");
            var boris = await TestSeed.AddUserAsync(context, "Boris");
            var now = DateTime.UtcNow;
            await TestSeed.AddReviewAsync(context, recipe, anna, comment: "Older one", createdOn: now.AddDays(-2));
            await TestSeed.AddReviewAsync(context, recipe, boris, comment: "Newer one", createdOn: now);

            var result = await service.GetForRecipeAsync(recipe.Id);

            Assert.Equal(new[] { "Newer one", "Older one" }, result.Select(r => r.Comment));
            Assert.Equal("Boris", result[0].AuthorName);
        }

        [Fact]
        public async Task GetForRecipeAsync_SkipsDeletedReviewsAndOtherRecipes()
        {
            var (recipe, author) = await SeedRecipeAsync();
            var category = await TestSeed.AddCategoryAsync(context, "Other");
            var otherRecipe = await TestSeed.AddRecipeAsync(context, author, category, "Other recipe");
            var anna = await TestSeed.AddUserAsync(context, "Anna");
            var boris = await TestSeed.AddUserAsync(context, "Boris");
            var deleted = await TestSeed.AddReviewAsync(context, recipe, anna, comment: "Deleted");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();
            await TestSeed.AddReviewAsync(context, recipe, boris, comment: "Visible");
            await TestSeed.AddReviewAsync(context, otherRecipe, boris, comment: "Elsewhere");

            var result = await service.GetForRecipeAsync(recipe.Id);

            Assert.Single(result);
            Assert.Equal("Visible", result[0].Comment);
        }

        [Fact]
        public async Task HasUserReviewedAsync_ReflectsExistingReview()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var anna = await TestSeed.AddUserAsync(context, "Anna");
            var boris = await TestSeed.AddUserAsync(context, "Boris");
            await TestSeed.AddReviewAsync(context, recipe, anna);

            Assert.True(await service.HasUserReviewedAsync(recipe.Id, anna.Id));
            Assert.False(await service.HasUserReviewedAsync(recipe.Id, boris.Id));
        }

        //  DeleteAsync

        [Fact]
        public async Task DeleteAsync_ByAuthor_SoftDeletesAndReturnsRecipeId()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var review = await TestSeed.AddReviewAsync(context, recipe, reviewer);

            var recipeId = await service.DeleteAsync(review.Id, reviewer.Id, isAdmin: false);

            Assert.Equal(recipe.Id, recipeId);
            Assert.Empty(context.Reviews);
            Assert.True((await context.Reviews.IgnoreQueryFilters().SingleAsync()).IsDeleted);
        }

        [Fact]
        public async Task DeleteAsync_ByAnotherUser_ThrowsForbiddenAndKeepsReview()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");
            var review = await TestSeed.AddReviewAsync(context, recipe, reviewer);

            await Assert.ThrowsAsync<ForbiddenOperationException>(
                () => service.DeleteAsync(review.Id, stranger.Id, isAdmin: false));

            Assert.Single(context.Reviews);
        }

        [Fact]
        public async Task DeleteAsync_ByAdministrator_Succeeds()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var reviewer = await TestSeed.AddUserAsync(context, "Reviewer");
            var admin = await TestSeed.AddUserAsync(context, "Admin");
            var review = await TestSeed.AddReviewAsync(context, recipe, reviewer);

            var recipeId = await service.DeleteAsync(review.Id, admin.Id, isAdmin: true);

            Assert.Equal(recipe.Id, recipeId);
        }

        [Fact]
        public async Task DeleteAsync_WithMissingReview_ReturnsNull()
        {
            var result = await service.DeleteAsync(999, "user", isAdmin: false);

            Assert.Null(result);
        }

        [Fact]
        public async Task DeleteAsync_UpdatesRecipeRatingSummary()
        {
            var (recipe, _) = await SeedRecipeAsync();
            var anna = await TestSeed.AddUserAsync(context, "Anna");
            var boris = await TestSeed.AddUserAsync(context, "Boris");
            var annasReview = await TestSeed.AddReviewAsync(context, recipe, anna, rating: 5);
            await TestSeed.AddReviewAsync(context, recipe, boris, rating: 1);
            var recipeService = new RecipeService(context);

            var before = await recipeService.GetDetailsAsync(recipe.Id);
            await service.DeleteAsync(annasReview.Id, anna.Id, isAdmin: false);
            var after = await recipeService.GetDetailsAsync(recipe.Id);

            Assert.Equal(3.0, before!.AverageRating, 1);
            Assert.Equal(1, after!.ReviewsCount);
            Assert.Equal(1.0, after.AverageRating, 1);
        }

        //  helpers

        private async Task<(Recipe Recipe, ApplicationUser Author)> SeedRecipeAsync()
        {
            var author = await TestSeed.AddUserAsync(context, "Author");
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category);
            return (recipe, author);
        }

        private static ReviewFormModel ValidForm() => new() { Rating = 5, Comment = "Delicious, will cook again." };

        public void Dispose() => context.Dispose();
    }
}
