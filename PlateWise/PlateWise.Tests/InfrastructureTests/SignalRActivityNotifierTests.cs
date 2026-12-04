using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Models.Notifications;
using PlateWise.Web.Notifications;
using Xunit;

namespace PlateWise.Tests.InfrastructureTests
{
    public class SignalRActivityNotifierTests
    {
        private readonly Mock<INotificationService> notificationService = new();
        private readonly Mock<IClientProxy> authorProxy = new();
        private readonly SignalRActivityNotifier notifier;

        public SignalRActivityNotifierTests()
        {
            authorProxy
                .Setup(p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var clients = new Mock<IHubClients>();
            clients.Setup(c => c.User("author-1")).Returns(authorProxy.Object);

            var hubContext = new Mock<IHubContext<NotificationHub>>();
            hubContext.Setup(h => h.Clients).Returns(clients.Object);

            notifier = new SignalRActivityNotifier(
                notificationService.Object,
                hubContext.Object,
                NullLogger<SignalRActivityNotifier>.Instance);
        }

        [Fact]
        public async Task ReviewAddedAsync_SendsTheMessageToTheRecipeAuthor()
        {
            notificationService
                .Setup(s => s.BuildForReviewAsync(5, "reviewer-1", 4))
                .ReturnsAsync(new NotificationModel { RecipientId = "author-1", RecipeId = 5, Message = "Boris rated it." });

            await notifier.ReviewAddedAsync(5, "reviewer-1", 4);

            authorProxy.Verify(
                p => p.SendCoreAsync(
                    NotificationHub.ReceiveNotificationMethod,
                    It.Is<object?[]>(args => args.Length == 1),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task FavoriteAddedAsync_SendsTheMessageToTheRecipeAuthor()
        {
            notificationService
                .Setup(s => s.BuildForFavoriteAsync(5, "fan-1"))
                .ReturnsAsync(new NotificationModel { RecipientId = "author-1", RecipeId = 5, Message = "Anna saved it." });

            await notifier.FavoriteAddedAsync(5, "fan-1");

            authorProxy.Verify(
                p => p.SendCoreAsync(NotificationHub.ReceiveNotificationMethod, It.IsAny<object?[]>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ReviewAddedAsync_WhenNobodyShouldBeNotified_SendsNothing()
        {
            notificationService
                .Setup(s => s.BuildForReviewAsync(5, "author-1", 5))
                .ReturnsAsync((NotificationModel?)null);

            await notifier.ReviewAddedAsync(5, "author-1", 5);

            authorProxy.Verify(
                p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ReviewAddedAsync_WhenBuildingFails_DoesNotThrow()
        {
            notificationService
                .Setup(s => s.BuildForReviewAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>()))
                .ThrowsAsync(new InvalidOperationException("Database is down"));

            var exception = await Record.ExceptionAsync(() => notifier.ReviewAddedAsync(5, "reviewer-1", 4));

            Assert.Null(exception);
        }
    }
}
