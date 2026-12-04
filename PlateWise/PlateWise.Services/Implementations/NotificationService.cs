using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Notifications;

namespace PlateWise.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private const string UnknownUserName = "Someone";

        private readonly PlateWiseDbContext context;

        public NotificationService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<NotificationModel?> BuildForReviewAsync(int recipeId, string reviewerId, int rating)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reviewerId);

            var recipe = await FindRecipeAsync(recipeId);

            if (recipe == null || recipe.AuthorId == reviewerId)
            {
                return null;
            }

            var name = await GetDisplayNameAsync(reviewerId);

            return new NotificationModel
            {
                RecipientId = recipe.AuthorId,
                RecipeId = recipeId,
                Message = $"{name} rated your recipe “{recipe.Title}” {rating}/5."
            };
        }

        public async Task<NotificationModel?> BuildForFavoriteAsync(int recipeId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var recipe = await FindRecipeAsync(recipeId);

            if (recipe == null || recipe.AuthorId == userId)
            {
                return null;
            }

            var name = await GetDisplayNameAsync(userId);

            return new NotificationModel
            {
                RecipientId = recipe.AuthorId,
                RecipeId = recipeId,
                Message = $"{name} saved your recipe “{recipe.Title}” to favorites."
            };
        }

        private async Task<RecipeInfo?> FindRecipeAsync(int recipeId)
        {
            return await context.Recipes
                .AsNoTracking()
                .Where(r => r.Id == recipeId)
                .Select(r => new RecipeInfo { Title = r.Title, AuthorId = r.AuthorId })
                .FirstOrDefaultAsync();
        }

        private async Task<string> GetDisplayNameAsync(string userId)
        {
            var name = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.DisplayName)
                .FirstOrDefaultAsync();

            return string.IsNullOrWhiteSpace(name) ? UnknownUserName : name;
        }

        private sealed class RecipeInfo
        {
            public string Title { get; set; } = string.Empty;

            public string AuthorId { get; set; } = string.Empty;
        }
    }
}
