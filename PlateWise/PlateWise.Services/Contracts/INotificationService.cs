using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Notifications;

namespace PlateWise.Services.Contracts
{
    public interface INotificationService
    {
        Task<NotificationModel?> BuildForReviewAsync(int recipeId, string reviewerId, int rating);

        Task<NotificationModel?> BuildForFavoriteAsync(int recipeId, string userId);
    }
}
