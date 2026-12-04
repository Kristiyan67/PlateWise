using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PlateWise.Common.Constants;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Reviews;
using PlateWise.Tests.Helpers;
using PlateWise.Web.Controllers;
using PlateWise.Web.Notifications;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class ReviewsControllerTests
    {
        private readonly Mock<IReviewService> reviewService = new();
        private readonly Mock<IActivityNotifier> notifier = new();
        private readonly ReviewsController controller;

        public ReviewsControllerTests()
        {
            controller = new ReviewsController(reviewService.Object, notifier.Object);
            ControllerTestHelper.AttachUser(controller);
        }

        [Fact]
        public async Task Create_WithValidModel_CallsServiceAndRedirectsToReviews()
        {
            var result = await controller.Create(5, new ReviewFormModel { Rating = 4, Comment = "Great dish!" });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal("Recipes", redirect.ControllerName);
            Assert.Equal(5, redirect.RouteValues!["id"]);
            Assert.Equal("reviews", redirect.Fragment);
            Assert.NotNull(controller.TempData["Success"]);
            reviewService.Verify(s => s.CreateAsync(5, "user-1", It.IsAny<ReviewFormModel>()), Times.Once);
        }

        [Fact]
        public async Task Create_WithInvalidModelState_DoesNotCallService()
        {
            controller.ModelState.AddModelError("Comment", "Comment is required.");

            var result = await controller.Create(5, new ReviewFormModel());

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Comment is required.", controller.TempData["Error"]);
            reviewService.Verify(
                s => s.CreateAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<ReviewFormModel>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_WhenBusinessRuleFails_ShowsErrorMessage()
        {
            reviewService
                .Setup(s => s.CreateAsync(5, "user-1", It.IsAny<ReviewFormModel>()))
                .ThrowsAsync(new BusinessRuleException("You have already reviewed this recipe."));

            var result = await controller.Create(5, new ReviewFormModel { Rating = 3, Comment = "Fine." });

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("You have already reviewed this recipe.", controller.TempData["Error"]);
        }

        [Fact]
        public async Task Delete_WhenSuccessful_RedirectsToRecipe()
        {
            reviewService.Setup(s => s.DeleteAsync(9, "user-1", false)).ReturnsAsync((int?)5);

            var result = await controller.Delete(9);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(5, redirect.RouteValues!["id"]);
        }

        [Fact]
        public async Task Delete_WithMissingReview_ReturnsNotFound()
        {
            reviewService.Setup(s => s.DeleteAsync(9, "user-1", false)).ReturnsAsync((int?)null);

            var result = await controller.Delete(9);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_WhenUserIsNotAllowed_ReturnsForbid()
        {
            reviewService
                .Setup(s => s.DeleteAsync(9, "user-1", false))
                .ThrowsAsync(new ForbiddenOperationException("No."));

            var result = await controller.Delete(9);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Delete_ByAdministrator_PassesAdminFlagToService()
        {
            ControllerTestHelper.AttachUser(controller, "admin-1", RoleNames.Administrator);
            reviewService.Setup(s => s.DeleteAsync(9, "admin-1", true)).ReturnsAsync((int?)5);

            var result = await controller.Delete(9);

            Assert.IsType<RedirectToActionResult>(result);
            reviewService.Verify(s => s.DeleteAsync(9, "admin-1", true), Times.Once);
        }

        [Fact]
        public async Task Create_WhenSuccessful_NotifiesTheRecipeAuthor()
        {
            await controller.Create(5, new ReviewFormModel { Rating = 4, Comment = "Great dish!" });

            notifier.Verify(n => n.ReviewAddedAsync(5, "user-1", 4), Times.Once);
        }

        [Fact]
        public async Task Create_WhenBusinessRuleFails_DoesNotNotify()
        {
            reviewService
                .Setup(s => s.CreateAsync(5, "user-1", It.IsAny<ReviewFormModel>()))
                .ThrowsAsync(new BusinessRuleException("You have already reviewed this recipe."));

            await controller.Create(5, new ReviewFormModel { Rating = 3, Comment = "Fine." });

            notifier.Verify(
                n => n.ReviewAddedAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }
    }
}
