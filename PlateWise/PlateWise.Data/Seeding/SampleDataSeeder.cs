using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Enums;
using PlateWise.Data.Models;

namespace PlateWise.Data.Seeding
{
    public static class SampleDataSeeder
    {
        private sealed record SampleIngredient(string Name, decimal Quantity, MeasurementUnit Unit);

        private sealed record SampleRecipe(
            string Title,
            string Description,
            string Instructions,
            int PreparationMinutes,
            int CookingMinutes,
            int Servings,
            Difficulty Difficulty,
            string Category,
            SampleIngredient[] Ingredients);

        private static readonly SampleRecipe[] Samples =
        {
            new(
            "Banitsa with feta",
            "The classic Bulgarian breakfast: crispy layers of phyllo with a creamy cheese and egg filling.",
            "Whisk the eggs with the yogurt, feta and a pinch of salt.\n" +
            "Brush a baking tray with oil. Lay a sheet of phyllo, spoon some filling on it and repeat until everything is used.\n" +
            "Dot the top with butter and bake at 190 C for about 35 minutes, until deep golden.\n" +
            "Let it rest for 10 minutes before cutting.",
            20, 35, 8, Difficulty.Medium, "Bulgarian",
            new[]
            {
                Ing("Phyllo pastry", 400, MeasurementUnit.Gram),
                Ing("Eggs", 4, MeasurementUnit.Piece),
                Ing("Yogurt", 250, MeasurementUnit.Gram),
                Ing("Feta cheese", 300, MeasurementUnit.Gram),
                Ing("Butter", 50, MeasurementUnit.Gram),
                Ing("Sunflower oil", 3, MeasurementUnit.Tablespoon)
            }),

            new(
            "Shopska salad",
            "Tomatoes, cucumbers and peppers topped with a generous snowfall of grated white cheese.",
            "Chop the tomatoes, cucumbers and peppers and slice the onion thinly.\n" +
            "Mix them in a bowl with the oil and a little salt.\n" +
            "Grate the feta over the top and finish with chopped parsley. Serve right away.",
            15, 0, 4, Difficulty.Easy, "Salad",
            new[]
            {
                Ing("Tomatoes", 4, MeasurementUnit.Piece),
                Ing("Cucumbers", 2, MeasurementUnit.Piece),
                Ing("Bell peppers", 2, MeasurementUnit.Piece),
                Ing("Onion", 1, MeasurementUnit.Piece),
                Ing("Feta cheese", 150, MeasurementUnit.Gram),
                Ing("Sunflower oil", 2, MeasurementUnit.Tablespoon),
                Ing("Parsley", 1, MeasurementUnit.Tablespoon),
                Ing("Salt", 1, MeasurementUnit.Teaspoon)
            }),

            new(
            "Tarator (cold yogurt soup)",
            "A refreshing summer soup of yogurt, cucumber, garlic and walnuts.",
            "Dice the cucumbers and crush the garlic with a little salt.\n" +
            "Whisk the yogurt with the cold water until smooth, then stir in the cucumbers and garlic.\n" +
            "Chop the walnuts and add them with a splash of oil. Chill for at least 30 minutes before serving.",
            15, 0, 4, Difficulty.Easy, "Soup",
            new[]
            {
                Ing("Yogurt", 500, MeasurementUnit.Gram),
                Ing("Cucumbers", 2, MeasurementUnit.Piece),
                Ing("Garlic cloves", 2, MeasurementUnit.Piece),
                Ing("Walnuts", 50, MeasurementUnit.Gram),
                Ing("Water", 250, MeasurementUnit.Milliliter),
                Ing("Sunflower oil", 1, MeasurementUnit.Tablespoon),
                Ing("Salt", 1, MeasurementUnit.Teaspoon)
            }),

            new(
            "Fluffy pancakes",
            "Thick, soft pancakes that are ready in 20 minutes and good with honey or jam.",
            "Mix the flour, sugar, baking powder and salt in a large bowl.\n" +
            "Whisk the eggs with the milk and melted butter, then pour into the dry mix and stir briefly. A few lumps are fine.\n" +
            "Cook small ladles of batter in a lightly oiled pan over medium heat, 2 minutes per side.",
            10, 15, 4, Difficulty.Easy, "Breakfast",
            new[]
            {
                Ing("Flour", 250, MeasurementUnit.Gram),
                Ing("Eggs", 2, MeasurementUnit.Piece),
                Ing("Milk", 300, MeasurementUnit.Milliliter),
                Ing("Sugar", 2, MeasurementUnit.Tablespoon),
                Ing("Baking powder", 2, MeasurementUnit.Teaspoon),
                Ing("Butter", 40, MeasurementUnit.Gram),
                Ing("Salt", 1, MeasurementUnit.Pinch)
            }),

            new(
            "Red lentil soup",
            "A warming vegan soup with carrots, paprika and a squeeze of lemon.",
            "Soften the chopped onion, carrots and garlic in olive oil for 5 minutes.\n" +
            "Stir in the paprika, then add the rinsed lentils and the water.\n" +
            "Simmer for 25 minutes until the lentils fall apart. Season with salt and finish with lemon juice.",
            10, 30, 4, Difficulty.Easy, "Vegan",
            new[]
            {
                Ing("Lentils", 250, MeasurementUnit.Gram),
                Ing("Onion", 1, MeasurementUnit.Piece),
                Ing("Carrots", 2, MeasurementUnit.Piece),
                Ing("Garlic cloves", 3, MeasurementUnit.Piece),
                Ing("Olive oil", 2, MeasurementUnit.Tablespoon),
                Ing("Paprika", 1, MeasurementUnit.Teaspoon),
                Ing("Water", 1, MeasurementUnit.Liter),
                Ing("Lemon", 1, MeasurementUnit.Piece),
                Ing("Salt", 1, MeasurementUnit.Teaspoon)
            }),

            new(
            "Creamy chicken pasta",
            "A quick weeknight dinner with golden chicken, garlic and a light cream sauce.",
            "Cook the pasta in salted water until al dente.\n" +
            "Season the sliced chicken and fry it in olive oil until golden, then add the crushed garlic for one minute.\n" +
            "Pour in the cream, add the grated cheese and simmer for 3 minutes. Toss with the pasta and finish with black pepper.",
            10, 20, 4, Difficulty.Medium, "Dinner",
            new[]
            {
                Ing("Chicken breast", 500, MeasurementUnit.Gram),
                Ing("Pasta", 400, MeasurementUnit.Gram),
                Ing("Cream", 200, MeasurementUnit.Milliliter),
                Ing("Cheddar cheese", 100, MeasurementUnit.Gram),
                Ing("Garlic cloves", 2, MeasurementUnit.Piece),
                Ing("Olive oil", 2, MeasurementUnit.Tablespoon),
                Ing("Black pepper", 1, MeasurementUnit.Pinch),
                Ing("Salt", 1, MeasurementUnit.Teaspoon)
            })
        };

        public static async Task SeedAsync(PlateWiseDbContext context, string? authorEmail)
        {
            if (string.IsNullOrWhiteSpace(authorEmail))
            {
                return;
            }

            if (await context.Recipes.IgnoreQueryFilters().AnyAsync())
            {
                return;
            }

            var author = await context.Users.FirstOrDefaultAsync(u => u.Email == authorEmail);

            if (author == null)
            {
                return;
            }

            var categories = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
            var ingredients = await context.Ingredients.ToDictionaryAsync(i => i.Name, i => i.Id);

            var now = DateTime.UtcNow;
            var index = 0;

            foreach (var sample in Samples)
            {
                index++;

                if (!categories.TryGetValue(sample.Category, out var categoryId)
                    || sample.Ingredients.Any(i => !ingredients.ContainsKey(i.Name)))
                {
                    continue;
                }

                context.Recipes.Add(new Recipe
                {
                    Title = sample.Title,
                    Description = sample.Description,
                    Instructions = sample.Instructions,
                    PreparationTimeMinutes = sample.PreparationMinutes,
                    CookingTimeMinutes = sample.CookingMinutes,
                    Servings = sample.Servings,
                    Difficulty = sample.Difficulty,
                    CategoryId = categoryId,
                    AuthorId = author.Id,
                    CreatedOn = now.AddMinutes(-index),
                    RecipeIngredients = sample.Ingredients
                        .Select(i => new RecipeIngredient
                        {
                            IngredientId = ingredients[i.Name],
                            Quantity = i.Quantity,
                            Unit = i.Unit
                        })
                        .ToList()
                });
            }

            await context.SaveChangesAsync();
        }

        private static SampleIngredient Ing(string name, decimal quantity, MeasurementUnit unit) =>
            new(name, quantity, unit);
    }
}
