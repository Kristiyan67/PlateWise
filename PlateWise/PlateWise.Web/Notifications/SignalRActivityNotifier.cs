using Microsoft.AspNetCore.SignalR;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Notifications;

namespace PlateWise.Web.Notifications
{
    public class SignalRActivityNotifier : IActivityNotifier
    {
        private readonly INotificationService notificationService;
        private readonly IHubContext<NotificationHub> hubContext;
        private readonly ILogger<SignalRActivityNotifier> logger;

        public SignalRActivityNotifier(
            INotificationService notificationService,
            IHubContext<NotificationHub> hubContext,
            ILogger<SignalRActivityNotifier> logger)
        {
            this.notificationService = notificationService;
            this.hubContext = hubContext;
            this.logger = logger;
        }

        public Task ReviewAddedAsync(int recipeId, string reviewerId, int rating) =>
            SendAsync(() => notificationService.BuildForReviewAsync(recipeId, reviewerId, rating));

        public Task FavoriteAddedAsync(int recipeId, string userId) =>
            SendAsync(() => notificationService.BuildForFavoriteAsync(recipeId, userId));

        private async Task SendAsync(Func<Task<NotificationModel?>> build)
        {
            try
            {
                var notification = await build();

                if (notification == null)
                {
                    return;
                }

                await hubContext.Clients
                    .User(notification.RecipientId)
                    .SendAsync(
                        NotificationHub.ReceiveNotificationMethod,
                        new { message = notification.Message, recipeId = notification.RecipeId });
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not send a live notification.");
            }
        }
    }
}
