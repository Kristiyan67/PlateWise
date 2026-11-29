using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Enums;
using PlateWise.Data.Models;

namespace PlateWise.Data.Seeding
{
    public static class ReferenceDataSeeder
    {
        public static async Task SeedAsync(PlateWiseDbContext context)
        {
            await SeedCategoriesAsync(context);
            await SeedIngredientsAsync(context);
        }

        private static async Task SeedCategoriesAsync(PlateWiseDbContext context)
        {
            if (await context.Categories.AnyAsync())
            {
                return;
            }

            context.Categories.AddRange(
                new Category { Name = "Breakfast", Description = "Start the day with something good." },
                new Category { Name = "Lunch", Description = "Quick and filling midday meals." },
                new Category { Name = "Dinner", Description = "Main dishes for the evening." },
                new Category { Name = "Soup", Description = "Warm bowls for any season." },
                new Category { Name = "Salad", Description = "Fresh and light." },
                new Category { Name = "Dessert", Description = "Sweet treats and baking." },
                new Category { Name = "Snack", Description = "Small bites between meals." },
                new Category { Name = "Vegetarian", Description = "Meals without meat." },
                new Category { Name = "Vegan", Description = "Fully plant-based recipes." },
                new Category { Name = "Bulgarian", Description = "Traditional Bulgarian cuisine." });

            await context.SaveChangesAsync();
        }

        private static async Task SeedIngredientsAsync(PlateWiseDbContext context)
        {
            if (await context.Ingredients.IgnoreQueryFilters().AnyAsync())
            {
                return;
            }

            var ingredients = new (string Name, MeasurementUnit Unit)[]
            {
            ("Flour", MeasurementUnit.Gram),
            ("Sugar", MeasurementUnit.Gram),
            ("Salt", MeasurementUnit.Teaspoon),
            ("Black pepper", MeasurementUnit.Pinch),
            ("Paprika", MeasurementUnit.Teaspoon),
            ("Baking powder", MeasurementUnit.Teaspoon),
            ("Vanilla extract", MeasurementUnit.Teaspoon),
            ("Butter", MeasurementUnit.Gram),
            ("Olive oil", MeasurementUnit.Tablespoon),
            ("Sunflower oil", MeasurementUnit.Tablespoon),
            ("Honey", MeasurementUnit.Tablespoon),
            ("Eggs", MeasurementUnit.Piece),
            ("Milk", MeasurementUnit.Milliliter),
            ("Cream", MeasurementUnit.Milliliter),
            ("Water", MeasurementUnit.Milliliter),
            ("Yogurt", MeasurementUnit.Gram),
            ("Feta cheese", MeasurementUnit.Gram),
            ("Cheddar cheese", MeasurementUnit.Gram),
            ("Chicken breast", MeasurementUnit.Gram),
            ("Minced meat", MeasurementUnit.Gram),
            ("Pork", MeasurementUnit.Gram),
            ("Beef", MeasurementUnit.Gram),
            ("Rice", MeasurementUnit.Gram),
            ("Pasta", MeasurementUnit.Gram),
            ("Oats", MeasurementUnit.Gram),
            ("Beans", MeasurementUnit.Gram),
            ("Lentils", MeasurementUnit.Gram),
            ("Phyllo pastry", MeasurementUnit.Gram),
            ("Walnuts", MeasurementUnit.Gram),
            ("Potatoes", MeasurementUnit.Piece),
            ("Onion", MeasurementUnit.Piece),
            ("Garlic cloves", MeasurementUnit.Piece),
            ("Tomatoes", MeasurementUnit.Piece),
            ("Cucumbers", MeasurementUnit.Piece),
            ("Carrots", MeasurementUnit.Piece),
            ("Bell peppers", MeasurementUnit.Piece),
            ("Lemon", MeasurementUnit.Piece),
            ("Apples", MeasurementUnit.Piece),
            ("Bananas", MeasurementUnit.Piece),
            ("Parsley", MeasurementUnit.Tablespoon)
            };

            context.Ingredients.AddRange(
                ingredients.Select(i => new Ingredient { Name = i.Name, DefaultUnit = i.Unit }));

            await context.SaveChangesAsync();
        }
    }
}
