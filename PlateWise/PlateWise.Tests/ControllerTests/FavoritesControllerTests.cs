using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Tests.Helpers;
using PlateWise.Web.Controllers;
using PlateWise.Web.ViewModels.Favorites;
using PlateWise.Web.Notifications;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class FavoritesControllerTests
    {
        private readonly Mock<IFavoriteService> favoriteService = new();
        private readonly Mock<IActivityNotifier> notifier = new();
        private readonly FavoritesController controller;
        private readonly DefaultHttpContext httpContext;

        public FavoritesControllerTests()
        {
            controller = new FavoritesController(favoriteService.Object, notifier.Object);
            httpContext = ControllerTestHelper.AttachUser(controller);
        }

        [Fact]
        public async Task Index_ReturnsViewWithPagingFromService()
        {
            favoriteService
                .Setup(s => s.GetUserFavoritesAsync("user-1", 2, It.IsAny<int>()))
                .ReturnsAsync(new PaginatedResult<RecipeCardModel> { Page = 2, PageSize = 9, TotalCount = 20 });

            var result = await controller.Index(2);

            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<FavoritesListViewModel>(view.Model);
            Assert.Equal(2, model.Paging.CurrentPage);
            Assert.Equal(3, model.Paging.TotalPages);
        }

        [Fact]
        public async Task Toggle_AjaxRequest_ReturnsJsonWithNewState()
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            favoriteService.Setup(s => s.ToggleAsync(4, "user-1")).ReturnsAsync(true);

            var result = await controller.Toggle(4);

            var json = Assert.IsType<JsonResult>(result);
            var response = Assert.IsType<FavoriteToggleResponse>(json.Value);
            Assert.True(response.IsFavorite);
        }

        [Fact]
        public async Task Toggle_NormalRequest_RedirectsBackToRecipe()
        {
            favoriteService.Setup(s => s.ToggleAsync(4, "user-1")).ReturnsAsync(false);

            var result = await controller.Toggle(4);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal("Recipes", redirect.ControllerName);
            Assert.Equal(4, redirect.RouteValues!["id"]);
        }

        [Fact]
        public async Task Toggle_AjaxRequestForMissingRecipe_ReturnsNotFound()
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            favoriteService
                .Setup(s => s.ToggleAsync(4, "user-1"))
                .ThrowsAsync(new BusinessRuleException("The recipe does not exist."));

            var result = await controller.Toggle(4);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Toggle_NormalRequestForMissingRecipe_RedirectsToIndexWithError()
        {
            favoriteService
                .Setup(s => s.ToggleAsync(4, "user-1"))
                .ThrowsAsync(new BusinessRuleException("The recipe does not exist."));

            var result = await controller.Toggle(4);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("The recipe does not exist.", controller.TempData["Error"]);
        }

        [Fact]
        public async Task Toggle_WhenFavoriteIsAdded_NotifiesTheRecipeAuthor()
        {
            favoriteService.Setup(s => s.ToggleAsync(4, "user-1")).ReturnsAsync(true);

            await controller.Toggle(4);

            notifier.Verify(n => n.FavoriteAddedAsync(4, "user-1"), Times.Once);
        }

        [Fact]
        public async Task Toggle_WhenFavoriteIsRemoved_DoesNotNotify()
        {
            favoriteService.Setup(s => s.ToggleAsync(4, "user-1")).ReturnsAsync(false);

            await controller.Toggle(4);

            notifier.Verify(n => n.FavoriteAddedAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }
    }
}
