using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Admin;
using PlateWise.Services.Models.Shared;
using PlateWise.Tests.Helpers;
using PlateWise.Web.Areas.Admin.Controllers;
using PlateWise.Web.Areas.Admin.ViewModels;
using Xunit;

namespace PlateWise.Tests.ControllerTests.Admin
{
    public class AdminUsersAndRecipesControllerTests
    {
        [Fact]
        public async Task Users_Index_BuildsPagingForTheAdminArea()
        {
            var userService = new Mock<IAdminUserService>();
            userService
                .Setup(s => s.GetUsersAsync("ann", 2, It.IsAny<int>()))
                .ReturnsAsync(new PaginatedResult<AdminUserModel> { Page = 2, PageSize = 15, TotalCount = 40 });
            var controller = CreateUsersController(userService);

            var result = await controller.Index("ann", 2);

            var model = Assert.IsType<AdminUserListViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.Equal("Admin", model.Paging.Area);
            Assert.Equal(3, model.Paging.TotalPages);
            Assert.Equal("ann", model.Paging.RouteValues["search"]);
            Assert.Equal("admin-1", model.CurrentUserId);
        }

        [Fact]
        public async Task Users_SetAdministrator_WhenSuccessful_RedirectsWithMessage()
        {
            var userService = new Mock<IAdminUserService>();
            userService.Setup(s => s.SetAdministratorAsync("u-2", true, "admin-1")).ReturnsAsync(true);
            var controller = CreateUsersController(userService);

            var result = await controller.SetAdministrator("u-2", true);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("The user is now an administrator.", controller.TempData["Success"]);
        }

        [Fact]
        public async Task Users_SetAdministrator_OnYourself_ShowsErrorMessage()
        {
            var userService = new Mock<IAdminUserService>();
            userService
                .Setup(s => s.SetAdministratorAsync("admin-1", false, "admin-1"))
                .ThrowsAsync(new BusinessRuleException("You can't change your own role."));
            var controller = CreateUsersController(userService);

            var result = await controller.SetAdministrator("admin-1", false);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("You can't change your own role.", controller.TempData["Error"]);
        }

        [Fact]
        public async Task Users_SetAdministrator_ForMissingUser_ReturnsNotFound()
        {
            var userService = new Mock<IAdminUserService>();
            userService.Setup(s => s.SetAdministratorAsync("nobody", true, "admin-1")).ReturnsAsync(false);
            var controller = CreateUsersController(userService);

            Assert.IsType<NotFoundResult>(await controller.SetAdministrator("nobody", true));
        }

        [Fact]
        public async Task Recipes_Delete_PassesAdministratorFlagToService()
        {
            var recipeService = new Mock<IRecipeService>();
            recipeService.Setup(s => s.DeleteAsync(4, "admin-1", true)).ReturnsAsync(true);
            var controller = new RecipesController(recipeService.Object);
            ControllerTestHelper.AttachUser(controller, "admin-1", "Administrator");

            var result = await controller.Delete(4);

            Assert.IsType<RedirectToActionResult>(result);
            recipeService.Verify(s => s.DeleteAsync(4, "admin-1", true), Times.Once);
        }

        [Fact]
        public async Task Recipes_Delete_WithMissingRecipe_ReturnsNotFound()
        {
            var recipeService = new Mock<IRecipeService>();
            recipeService.Setup(s => s.DeleteAsync(4, "admin-1", true)).ReturnsAsync(false);
            var controller = new RecipesController(recipeService.Object);
            ControllerTestHelper.AttachUser(controller, "admin-1", "Administrator");

            Assert.IsType<NotFoundResult>(await controller.Delete(4));
        }

        private static UsersController CreateUsersController(Mock<IAdminUserService> userService)
        {
            var controller = new UsersController(userService.Object);
            ControllerTestHelper.AttachUser(controller, "admin-1", "Administrator");
            return controller;
        }
    }
}
