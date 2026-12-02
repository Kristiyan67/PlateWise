using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Services.Models.MealPlans;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class MealPlanServiceTests : IDisposable
    {
        private static readonly DateOnly Monday = new(2026, 12, 7);

        private readonly PlateWiseDbContext context;
        private readonly MealPlanService service;

        public MealPlanServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new MealPlanService(context);
        }

        //  CreateAsync

        [Fact]
        public async Task CreateAsync_WithValidModel_SavesTrimmedPlanForUser()
        {
            var user = await TestSeed.AddUserAsync(context, "Planner");

            var id = await service.CreateAsync(user.Id, new MealPlanFormModel { Name = "  My week  ", StartDate = Monday });

            var saved = await context.MealPlans.SingleAsync(m => m.Id == id);
            Assert.Equal("My week", saved.Name);
            Assert.Equal(Monday, saved.StartDate);
            Assert.Equal(user.Id, saved.UserId);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1999)]
        [InlineData(2101)]
        public async Task CreateAsync_WithImplausibleYear_ThrowsBusinessRuleException(int year)
        {
            var user = await TestSeed.AddUserAsync(context, "Planner");

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateAsync(user.Id, new MealPlanFormModel { Name = "Plan", StartDate = new DateOnly(year, 1, 1) }));
        }

        [Fact]
        public async Task CreateAsync_WithNullModel_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync("user", null!));
        }

        //  GetUserPlansAsync

        [Fact]
        public async Task GetUserPlansAsync_ReturnsOnlyOwnPlansNewestWeekFirst()
        {
            var user = await TestSeed.AddUserAsync(context, "Planner");
            var other = await TestSeed.AddUserAsync(context, "Other");
            await TestSeed.AddMealPlanAsync(context, user, "Older", Monday.AddDays(-7));
            await TestSeed.AddMealPlanAsync(context, user, "Newer", Monday);
            await TestSeed.AddMealPlanAsync(context, other, "Not mine", Monday);

            var result = await service.GetUserPlansAsync(user.Id);

            Assert.Equal(new[] { "Newer", "Older" }, result.Select(p => p.Name));
        }

        [Fact]
        public async Task GetUserPlansAsync_CountsEntriesAndSkipsDeletedPlans()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Lunch);
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Dinner);
            var deleted = await TestSeed.AddMealPlanAsync(context, user, "Deleted");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetUserPlansAsync(user.Id);

            var summary = Assert.Single(result);
            Assert.Equal(2, summary.EntriesCount);
            Assert.Equal(Monday.AddDays(6), summary.EndDate);
        }

        //  GetDetailsAsync

        [Fact]
        public async Task GetDetailsAsync_ReturnsEntriesOrderedByDateThenMeal()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday.AddDays(1), MealType.Breakfast);
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Dinner);
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Breakfast);

            var result = await service.GetDetailsAsync(plan.Id, user.Id);

            Assert.NotNull(result);
            Assert.Equal("My week", result.Name);
            Assert.Equal(
                new[] { (Monday, MealType.Breakfast), (Monday, MealType.Dinner), (Monday.AddDays(1), MealType.Breakfast) },
                result.Entries.Select(e => (e.Date, e.MealType)));
            Assert.All(result.Entries, e => Assert.Equal("Banitsa", e.RecipeTitle));
        }

        [Fact]
        public async Task GetDetailsAsync_ForAnotherUsersPlan_ReturnsNull()
        {
            var (_, plan, _) = await SeedPlanAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            var result = await service.GetDetailsAsync(plan.Id, stranger.Id);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetDetailsAsync_WithMissingId_ReturnsNull()
        {
            Assert.Null(await service.GetDetailsAsync(999, "user"));
        }

        //  DeleteAsync

        [Fact]
        public async Task DeleteAsync_ByOwner_SoftDeletesPlanAndHidesIt()
        {
            var (user, plan, _) = await SeedPlanAsync();

            var deleted = await service.DeleteAsync(plan.Id, user.Id);

            Assert.True(deleted);
            Assert.Empty(context.MealPlans);
            Assert.True((await context.MealPlans.IgnoreQueryFilters().SingleAsync()).IsDeleted);
            Assert.Null(await service.GetDetailsAsync(plan.Id, user.Id));
        }

        [Fact]
        public async Task DeleteAsync_ByAnotherUser_ReturnsFalseAndKeepsPlan()
        {
            var (_, plan, _) = await SeedPlanAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            var deleted = await service.DeleteAsync(plan.Id, stranger.Id);

            Assert.False(deleted);
            Assert.Single(context.MealPlans);
        }

        [Fact]
        public async Task DeleteAsync_WithMissingId_ReturnsFalse()
        {
            Assert.False(await service.DeleteAsync(999, "user"));
        }

        //  AddEntryAsync

        [Fact]
        public async Task AddEntryAsync_WithValidModel_SavesEntry()
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            var added = await service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday.AddDays(2), MealType.Lunch, 3));

            Assert.True(added);
            var saved = await context.MealPlanEntries.SingleAsync();
            Assert.Equal(recipe.Id, saved.RecipeId);
            Assert.Equal(Monday.AddDays(2), saved.Date);
            Assert.Equal(MealType.Lunch, saved.MealType);
            Assert.Equal(3, saved.Servings);
        }

        [Fact]
        public async Task AddEntryAsync_OnLastDayOfThePlan_IsAllowed()
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            var added = await service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday.AddDays(6)));

            Assert.True(added);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(7)]
        public async Task AddEntryAsync_OutsideThePlanWeek_ThrowsBusinessRuleException(int dayOffset)
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday.AddDays(dayOffset))));

            Assert.Empty(context.MealPlanEntries);
        }

        [Fact]
        public async Task AddEntryAsync_ToAnotherUsersPlan_ReturnsFalseAndAddsNothing()
        {
            var (_, plan, recipe) = await SeedPlanAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            var added = await service.AddEntryAsync(plan.Id, stranger.Id, EntryForm(recipe.Id, Monday));

            Assert.False(added);
            Assert.Empty(context.MealPlanEntries);
        }

        [Fact]
        public async Task AddEntryAsync_WithUnknownRecipe_ThrowsBusinessRuleException()
        {
            var (user, plan, _) = await SeedPlanAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(999, Monday)));
        }

        [Fact]
        public async Task AddEntryAsync_WithDeletedRecipe_ThrowsBusinessRuleException()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday)));
        }

        [Fact]
        public async Task AddEntryAsync_WithSameRecipeDateAndMeal_ThrowsBusinessRuleException()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Dinner);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday, MealType.Dinner)));

            Assert.Single(context.MealPlanEntries);
        }

        [Fact]
        public async Task AddEntryAsync_SameRecipeAtAnotherMeal_IsAllowed()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Dinner);

            var added = await service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday, MealType.Lunch));

            Assert.True(added);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(51)]
        [InlineData(-3)]
        public async Task AddEntryAsync_WithServingsOutOfRange_ThrowsBusinessRuleException(int servings)
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday, servings: servings)));
        }

        [Fact]
        public async Task AddEntryAsync_WithUndefinedMealType_ThrowsBusinessRuleException()
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday, (MealType)99)));
        }

        [Fact]
        public async Task AddEntryAsync_WhenPlanIsFull_ThrowsBusinessRuleException()
        {
            var (user, plan, recipe) = await SeedPlanAsync();

            for (var i = 0; i < ValidationConstants.MealPlan.MaxEntriesPerPlan; i++)
            {
                context.MealPlanEntries.Add(new MealPlanEntry
                {
                    MealPlanId = plan.Id,
                    RecipeId = recipe.Id,
                    Date = Monday,
                    MealType = MealType.Snack,
                    Servings = 1
                });
            }

            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.AddEntryAsync(plan.Id, user.Id, EntryForm(recipe.Id, Monday.AddDays(1))));
        }

        //  RemoveEntryAsync

        [Fact]
        public async Task RemoveEntryAsync_ByOwner_RemovesEntry()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var entry = await TestSeed.AddEntryAsync(context, plan, recipe);

            var removed = await service.RemoveEntryAsync(plan.Id, entry.Id, user.Id);

            Assert.True(removed);
            Assert.Empty(context.MealPlanEntries);
        }

        [Fact]
        public async Task RemoveEntryAsync_ByAnotherUser_ReturnsFalseAndKeepsEntry()
        {
            var (_, plan, recipe) = await SeedPlanAsync();
            var entry = await TestSeed.AddEntryAsync(context, plan, recipe);
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            var removed = await service.RemoveEntryAsync(plan.Id, entry.Id, stranger.Id);

            Assert.False(removed);
            Assert.Single(context.MealPlanEntries);
        }

        [Fact]
        public async Task RemoveEntryAsync_WithEntryFromAnotherPlan_ReturnsFalse()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var otherPlan = await TestSeed.AddMealPlanAsync(context, user, "Other plan");
            var entry = await TestSeed.AddEntryAsync(context, otherPlan, recipe);

            var removed = await service.RemoveEntryAsync(plan.Id, entry.Id, user.Id);

            Assert.False(removed);
            Assert.Single(context.MealPlanEntries);
        }

        //  GetRecipeOptionsAsync

        [Fact]
        public async Task GetRecipeOptionsAsync_ReturnsAlphabeticalAndSkipsDeleted()
        {
            var user = await TestSeed.AddUserAsync(context, "Planner");
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, user, category, "Moussaka");
            await TestSeed.AddRecipeAsync(context, user, category, "Banitsa");
            var deleted = await TestSeed.AddRecipeAsync(context, user, category, "Aardvark stew");
            deleted.IsDeleted = true;
            await context.SaveChangesAsync();

            var result = await service.GetRecipeOptionsAsync();

            Assert.Equal(new[] { "Banitsa", "Moussaka" }, result.Select(r => r.Name));
        }

        //  GetShoppingListAsync

        [Fact]
        public async Task GetShoppingListAsync_ScalesQuantitiesByPlannedServings()
        {
            var (user, plan, recipe) = await SeedPlanAsync(); // the recipe is written for 4 servings
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, flour, 200, MeasurementUnit.Gram);
            await TestSeed.AddEntryAsync(context, plan, recipe, servings: 2);

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            Assert.NotNull(list);
            var item = Assert.Single(list.Items);
            Assert.Equal("Flour", item.IngredientName);
            Assert.Equal(100m, item.Quantity);
            Assert.Equal(MeasurementUnit.Gram, item.Unit);
        }

        [Fact]
        public async Task GetShoppingListAsync_AddsUpTheSameIngredientAcrossEntries()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, flour, 200, MeasurementUnit.Gram);
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday, MealType.Lunch, servings: 4);
            await TestSeed.AddEntryAsync(context, plan, recipe, Monday.AddDays(1), MealType.Dinner, servings: 2);

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            var item = Assert.Single(list!.Items);
            Assert.Equal(300m, item.Quantity); // 200 + 100
        }

        [Fact]
        public async Task GetShoppingListAsync_CombinesKilogramsAndGrams()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var second = await AddSecondRecipeAsync(user, "Second recipe");
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, flour, 1, MeasurementUnit.Kilogram);
            await TestSeed.AddRecipeIngredientAsync(context, second, flour, 500, MeasurementUnit.Gram);
            await TestSeed.AddEntryAsync(context, plan, recipe, servings: 4);
            await TestSeed.AddEntryAsync(context, plan, second, servings: 4);

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            var item = Assert.Single(list!.Items);
            Assert.Equal(1.5m, item.Quantity);
            Assert.Equal(MeasurementUnit.Kilogram, item.Unit);
        }

        [Fact]
        public async Task GetShoppingListAsync_KeepsIncompatibleUnitsOnSeparateLines()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var second = await AddSecondRecipeAsync(user, "Second recipe");
            var milk = await TestSeed.AddIngredientAsync(context, "Milk");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, milk, 1, MeasurementUnit.Cup);
            await TestSeed.AddRecipeIngredientAsync(context, second, milk, 200, MeasurementUnit.Milliliter);
            await TestSeed.AddEntryAsync(context, plan, recipe, servings: 4);
            await TestSeed.AddEntryAsync(context, plan, second, servings: 4);

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            Assert.Equal(2, list!.Items.Count);
            Assert.Contains(list.Items, i => i.Unit == MeasurementUnit.Cup && i.Quantity == 1m);
            Assert.Contains(list.Items, i => i.Unit == MeasurementUnit.Milliliter && i.Quantity == 200m);
        }

        [Fact]
        public async Task GetShoppingListAsync_IsSortedByIngredientName()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var sugar = await TestSeed.AddIngredientAsync(context, "Sugar");
            var butter = await TestSeed.AddIngredientAsync(context, "Butter");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, sugar, 100);
            await TestSeed.AddRecipeIngredientAsync(context, recipe, butter, 50);
            await TestSeed.AddEntryAsync(context, plan, recipe);

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            Assert.Equal(new[] { "Butter", "Sugar" }, list!.Items.Select(i => i.IngredientName));
        }

        [Fact]
        public async Task GetShoppingListAsync_IgnoresEntriesOfDeletedRecipes()
        {
            var (user, plan, recipe) = await SeedPlanAsync();
            var flour = await TestSeed.AddIngredientAsync(context, "Flour");
            await TestSeed.AddRecipeIngredientAsync(context, recipe, flour, 200);
            await TestSeed.AddEntryAsync(context, plan, recipe);
            recipe.IsDeleted = true;
            await context.SaveChangesAsync();

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            Assert.NotNull(list);
            Assert.Empty(list.Items);
        }

        [Fact]
        public async Task GetShoppingListAsync_ForEmptyPlan_ReturnsEmptyList()
        {
            var (user, plan, _) = await SeedPlanAsync();

            var list = await service.GetShoppingListAsync(plan.Id, user.Id);

            Assert.NotNull(list);
            Assert.Equal("My week", list.PlanName);
            Assert.Empty(list.Items);
        }

        [Fact]
        public async Task GetShoppingListAsync_ForAnotherUsersPlan_ReturnsNull()
        {
            var (_, plan, _) = await SeedPlanAsync();
            var stranger = await TestSeed.AddUserAsync(context, "Stranger");

            Assert.Null(await service.GetShoppingListAsync(plan.Id, stranger.Id));
        }

        //  helpers

        private async Task<(ApplicationUser User, MealPlan Plan, Recipe Recipe)> SeedPlanAsync()
        {
            var user = await TestSeed.AddUserAsync(context, "Planner");
            var author = await TestSeed.AddUserAsync(context, "Author");
            var category = await TestSeed.AddCategoryAsync(context);
            var recipe = await TestSeed.AddRecipeAsync(context, author, category, "Banitsa");
            var plan = await TestSeed.AddMealPlanAsync(context, user, "My week", Monday);

            return (user, plan, recipe);
        }

        private async Task<Recipe> AddSecondRecipeAsync(ApplicationUser author, string title)
        {
            var category = await context.Categories.FirstAsync();
            return await TestSeed.AddRecipeAsync(context, author, category, title);
        }

        private static MealPlanEntryFormModel EntryForm(
            int recipeId,
            DateOnly date,
            MealType mealType = MealType.Dinner,
            int servings = 2) => new()
            {
                RecipeId = recipeId,
                Date = date,
                MealType = mealType,
                Servings = servings
            };

        public void Dispose() => context.Dispose();
    }
}
