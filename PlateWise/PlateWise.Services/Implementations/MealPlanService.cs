using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.MealPlans;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Implementations
{
    public class MealPlanService : IMealPlanService
    {
        private const int MinStartYear = 2000;
        private const int MaxStartYear = 2100;
        private const int MaxRecipeOptions = 200;

        private readonly PlateWiseDbContext context;

        public MealPlanService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<IReadOnlyList<MealPlanSummaryModel>> GetUserPlansAsync(string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            return await context.MealPlans
                .AsNoTracking()
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.StartDate)
                .ThenByDescending(m => m.Id)
                .Select(m => new MealPlanSummaryModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    StartDate = m.StartDate,
                    EntriesCount = m.Entries.Count
                })
                .ToListAsync();
        }

        public async Task<MealPlanDetailsModel?> GetDetailsAsync(int planId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            return await context.MealPlans
                .AsNoTracking()
                .Where(m => m.Id == planId && m.UserId == userId)
                .Select(m => new MealPlanDetailsModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    StartDate = m.StartDate,
                    Entries = m.Entries
                        .OrderBy(e => e.Date)
                        .ThenBy(e => e.MealType)
                        .ThenBy(e => e.Id)
                        .Select(e => new MealPlanEntryModel
                        {
                            Id = e.Id,
                            Date = e.Date,
                            MealType = e.MealType,
                            Servings = e.Servings,
                            RecipeId = e.RecipeId,
                            RecipeTitle = e.Recipe.Title
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CreateAsync(string userId, MealPlanFormModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            if (model.StartDate.Year < MinStartYear || model.StartDate.Year > MaxStartYear)
            {
                throw new BusinessRuleException("Please choose a valid start date.");
            }

            var plan = new MealPlan
            {
                Name = model.Name.Trim(),
                StartDate = model.StartDate,
                UserId = userId
            };

            context.MealPlans.Add(plan);
            await context.SaveChangesAsync();

            return plan.Id;
        }

        public async Task<bool> DeleteAsync(int planId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var plan = await context.MealPlans
                .FirstOrDefaultAsync(m => m.Id == planId && m.UserId == userId);

            if (plan == null)
            {
                return false;
            }

            plan.IsDeleted = true;
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> AddEntryAsync(int planId, string userId, MealPlanEntryFormModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var plan = await context.MealPlans
                .AsNoTracking()
                .Where(m => m.Id == planId && m.UserId == userId)
                .Select(m => new { m.StartDate, EntriesCount = m.Entries.Count })
                .FirstOrDefaultAsync();

            if (plan == null)
            {
                return false;
            }

            var lastDay = plan.StartDate.AddDays(ValidationConstants.MealPlan.DaysInPlan - 1);

            if (model.Date < plan.StartDate || model.Date > lastDay)
            {
                throw new BusinessRuleException("The date must be inside the week of this plan.");
            }

            if (model.Servings < ValidationConstants.MealPlanEntry.MinServings
                || model.Servings > ValidationConstants.MealPlanEntry.MaxServings)
            {
                throw new BusinessRuleException(
                    $"Servings must be between {ValidationConstants.MealPlanEntry.MinServings} and {ValidationConstants.MealPlanEntry.MaxServings}.");
            }

            if (!Enum.IsDefined(model.MealType))
            {
                throw new BusinessRuleException("Please choose a valid meal.");
            }

            if (plan.EntriesCount >= ValidationConstants.MealPlan.MaxEntriesPerPlan)
            {
                throw new BusinessRuleException(
                    $"A plan can hold at most {ValidationConstants.MealPlan.MaxEntriesPerPlan} meals.");
            }

            var recipeExists = await context.Recipes.AnyAsync(r => r.Id == model.RecipeId);

            if (!recipeExists)
            {
                throw new BusinessRuleException("The selected recipe does not exist.");
            }

            var alreadyPlanned = await context.MealPlanEntries.AnyAsync(e =>
                e.MealPlanId == planId
                && e.Date == model.Date
                && e.MealType == model.MealType
                && e.RecipeId == model.RecipeId);

            if (alreadyPlanned)
            {
                throw new BusinessRuleException("This recipe is already planned for that meal.");
            }

            context.MealPlanEntries.Add(new MealPlanEntry
            {
                MealPlanId = planId,
                RecipeId = model.RecipeId,
                Date = model.Date,
                MealType = model.MealType,
                Servings = model.Servings
            });

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveEntryAsync(int planId, int entryId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var entry = await context.MealPlanEntries.FirstOrDefaultAsync(e =>
                e.Id == entryId
                && e.MealPlanId == planId
                && e.MealPlan.UserId == userId);

            if (entry == null)
            {
                return false;
            }

            context.MealPlanEntries.Remove(entry);
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<IReadOnlyList<LookupItemModel>> GetRecipeOptionsAsync()
        {
            return await context.Recipes
                .AsNoTracking()
                .OrderBy(r => r.Title)
                .ThenBy(r => r.Id)
                .Take(MaxRecipeOptions)
                .Select(r => new LookupItemModel { Id = r.Id, Name = r.Title })
                .ToListAsync();
        }

        public async Task<ShoppingListModel?> GetShoppingListAsync(int planId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var plan = await context.MealPlans
                .AsNoTracking()
                .Where(m => m.Id == planId && m.UserId == userId)
                .Select(m => new { m.Name, m.StartDate })
                .FirstOrDefaultAsync();

            if (plan == null)
            {
                return null;
            }

            var lines = await context.MealPlanEntries
                .AsNoTracking()
                .Where(e => e.MealPlanId == planId)
                .SelectMany(e => e.Recipe.RecipeIngredients.Select(ri => new IngredientLine
                {
                    IngredientId = ri.IngredientId,
                    IngredientName = ri.Ingredient.Name,
                    Unit = ri.Unit,
                    Quantity = ri.Quantity,
                    PlannedServings = e.Servings,
                    RecipeServings = e.Recipe.Servings
                }))
                .ToListAsync();

            var items = lines
                .Select(line =>
                {
                    var scaled = line.Quantity * line.PlannedServings / Math.Max(1, line.RecipeServings);
                    var (quantity, unit) = ToBaseUnit(scaled, line.Unit);

                    return new { line.IngredientId, line.IngredientName, Quantity = quantity, Unit = unit };
                })
                .GroupBy(x => new { x.IngredientId, x.Unit })
                .Select(group =>
                {
                    var (quantity, unit) = ToDisplayUnit(group.Sum(x => x.Quantity), group.Key.Unit);

                    return new ShoppingListItemModel
                    {
                        IngredientName = group.First().IngredientName,
                        Quantity = Math.Round(quantity, 2),
                        Unit = unit
                    };
                })
                .OrderBy(i => i.IngredientName)
                .ThenBy(i => i.Unit)
                .ToList();

            return new ShoppingListModel
            {
                PlanId = planId,
                PlanName = plan.Name,
                StartDate = plan.StartDate,
                Items = items
            };
        }

        private static (decimal Quantity, MeasurementUnit Unit) ToBaseUnit(decimal quantity, MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Kilogram => (quantity * 1000, MeasurementUnit.Gram),
            MeasurementUnit.Liter => (quantity * 1000, MeasurementUnit.Milliliter),
            _ => (quantity, unit)
        };

        private static (decimal Quantity, MeasurementUnit Unit) ToDisplayUnit(decimal quantity, MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Gram when quantity >= 1000 => (quantity / 1000, MeasurementUnit.Kilogram),
            MeasurementUnit.Milliliter when quantity >= 1000 => (quantity / 1000, MeasurementUnit.Liter),
            _ => (quantity, unit)
        };

        private sealed class IngredientLine
        {
            public int IngredientId { get; set; }

            public string IngredientName { get; set; } = string.Empty;

            public MeasurementUnit Unit { get; set; }

            public decimal Quantity { get; set; }

            public int PlannedServings { get; set; }

            public int RecipeServings { get; set; }
        }
    }
}
