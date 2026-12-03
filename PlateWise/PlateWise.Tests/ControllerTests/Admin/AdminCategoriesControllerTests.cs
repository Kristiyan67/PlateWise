using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Admin;
using PlateWise.Tests.Helpers;
using PlateWise.Web.Areas.Admin.Controllers;
using Xunit;

namespace PlateWise.Tests.ControllerTests.Admin
{
    public class AdminCategoriesControllerTests
    {
        private readonly Mock<IAdminCategoryService> categoryService = new();
        private readonly CategoriesController controller;

        public AdminCategoriesControllerTests()
        {
            controller = new CategoriesController(categoryService.Object);
            ControllerTestHelper.AttachUser(controller, "admin-1", "Administrator");
        }

        [Fact]
        public async Task Create_WithValidModel_RedirectsToIndex()
        {
            var result = await controller.Create(new CategoryFormModel { Name = "Pizza" });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.NotNull(controller.TempData["Success"]);
        }

        [Fact]
        public async Task Create_WithInvalidModelState_ReturnsViewAndSkipsService()
        {
            controller.ModelState.AddModelError("Name", "Required");

            var result = await controller.Create(new CategoryFormModel());

            Assert.IsType<ViewResult>(result);
            categoryService.Verify(s => s.CreateAsync(It.IsAny<CategoryFormModel>()), Times.Never);
        }

        [Fact]
        public async Task Create_WithDuplicateName_ReturnsViewWithModelError()
        {
            categoryService
                .Setup(s => s.CreateAsync(It.IsAny<CategoryFormModel>()))
                .ThrowsAsync(new BusinessRuleException("A category with this name already exists."));

            var result = await controller.Create(new CategoryFormModel { Name = "Pizza" });

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Edit_Get_WithMissingCategory_ReturnsNotFound()
        {
            categoryService.Setup(s => s.GetForEditAsync(4)).ReturnsAsync((CategoryFormModel?)null);

            Assert.IsType<NotFoundResult>(await controller.Edit(4));
        }

        [Fact]
        public async Task Edit_Post_WithMissingCategory_ReturnsNotFound()
        {
            categoryService.Setup(s => s.UpdateAsync(4, It.IsAny<CategoryFormModel>())).ReturnsAsync(false);

            Assert.IsType<NotFoundResult>(await controller.Edit(4, new CategoryFormModel { Name = "Soup" }));
        }

        [Fact]
        public async Task Edit_Post_WhenSuccessful_RedirectsToIndex()
        {
            categoryService.Setup(s => s.UpdateAsync(4, It.IsAny<CategoryFormModel>())).ReturnsAsync(true);

            var result = await controller.Edit(4, new CategoryFormModel { Name = "Soup" });

            Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        [Fact]
        public async Task Delete_WhenCategoryIsInUse_ShowsErrorAndRedirects()
        {
            categoryService
                .Setup(s => s.DeleteAsync(4))
                .ThrowsAsync(new BusinessRuleException("This category is used by recipes."));

            var result = await controller.Delete(4);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("This category is used by recipes.", controller.TempData["Error"]);
        }

        [Fact]
        public async Task Delete_WithMissingCategory_ReturnsNotFound()
        {
            categoryService.Setup(s => s.DeleteAsync(4)).ReturnsAsync(false);

            Assert.IsType<NotFoundResult>(await controller.Delete(4));
        }

        [Fact]
        public async Task Delete_WhenSuccessful_RedirectsWithSuccessMessage()
        {
            categoryService.Setup(s => s.DeleteAsync(4)).ReturnsAsync(true);

            var result = await controller.Delete(4);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.NotNull(controller.TempData["Success"]);
        }
    }
}
