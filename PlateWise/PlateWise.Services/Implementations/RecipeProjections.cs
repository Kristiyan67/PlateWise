using System;
using System.Collections.Generic;
using System.Text;
using System.Linq.Expressions;
using PlateWise.Data.Models;
using PlateWise.Services.Models.Recipes;

namespace PlateWise.Services.Implementations
{
    internal static class RecipeProjections
    {
        public static readonly Expression<Func<Recipe, RecipeCardModel>> Card = r => new RecipeCardModel
        {
            Id = r.Id,
            Title = r.Title,
            Description = r.Description,
            ImageUrl = r.ImageUrl,
            CategoryName = r.Category.Name,
            AuthorName = r.Author.DisplayName,
            Difficulty = r.Difficulty,
            TotalTimeMinutes = r.PreparationTimeMinutes + r.CookingTimeMinutes,
            ReviewsCount = r.Reviews.Count,
            AverageRating = r.Reviews.Count == 0 ? 0 : r.Reviews.Average(x => x.Rating)
        };
    }
}
