using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.Controllers;
using PlateWise.Web.ViewModels.Recipes;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class RecipesControllerTests
    {
        private readonly Mock<IRecipeService> recipeService = new();
        private readonly RecipesController controller;

        public RecipesControllerTests()
        {
            var categoryService = new Mock<ICategoryService>();
            categoryService.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<LookupItemModel>());

            var ingredientService = new Mock<IIngredientService>();
            ingredientService.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<IngredientLookupModel>());

            controller = new RecipesController(recipeService.Object, categoryService.Object, ingredientService.Object);

            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "user-1") }, "test");
            var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        }

        [Fact]
        public async Task Details_WithUnknownId_ReturnsNotFound()
        {
            recipeService.Setup(s => s.GetDetailsAsync(5)).ReturnsAsync((RecipeDetailsModel?)null);

            var result = await controller.Details(5);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Create_WithValidModel_UsesLoggedInUserAndRedirectsToDetails()
        {
            recipeService
                .Setup(s => s.CreateAsync(It.IsAny<RecipeFormModel>(), "user-1"))
                .ReturnsAsync(7);

            var result = await controller.Create(new RecipeFormViewModel());

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal(7, redirect.RouteValues!["id"]);
        }

        [Fact]
        public async Task Create_WithInvalidModelState_ReturnsViewAndDoesNotCallService()
        {
            controller.ModelState.AddModelError("Title", "Required");

            var result = await controller.Create(new RecipeFormViewModel());

            Assert.IsType<ViewResult>(result);
            recipeService.Verify(
                s => s.CreateAsync(It.IsAny<RecipeFormModel>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_WhenBusinessRuleFails_ReturnsViewWithModelError()
        {
            recipeService
                .Setup(s => s.CreateAsync(It.IsAny<RecipeFormModel>(), It.IsAny<string>()))
                .ThrowsAsync(new BusinessRuleException("Rule broken."));

            var result = await controller.Create(new RecipeFormViewModel());

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Index_WithInvalidQueryString_FallsBackToDefaultFilter()
        {
            recipeService
                .Setup(s => s.GetAllAsync(It.IsAny<RecipeFilterModel>()))
                .ReturnsAsync(new PaginatedResult<RecipeCardModel>());
            controller.ModelState.AddModelError("Sort", "The value '99' is not valid.");

            var result = await controller.Index(new RecipeFilterModel { Search = "tampered" });

            Assert.IsType<ViewResult>(result);
            recipeService.Verify(
                s => s.GetAllAsync(It.Is<RecipeFilterModel>(f => f.Search == null)),
                Times.Once);
        }

        [Fact]
        public async Task Edit_Get_WhenUserIsNotAllowed_ReturnsForbid()
        {
            recipeService
                .Setup(s => s.GetForEditAsync(3, "user-1", false))
                .ThrowsAsync(new ForbiddenOperationException("No."));

            var result = await controller.Edit(3);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Edit_Post_WhenRecipeIsMissing_ReturnsNotFound()
        {
            recipeService
                .Setup(s => s.UpdateAsync(4, It.IsAny<RecipeFormModel>(), "user-1", false))
                .ReturnsAsync(false);

            var result = await controller.Edit(4, new RecipeFormViewModel());

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Post_WithValidModel_RedirectsToDetails()
        {
            recipeService
                .Setup(s => s.UpdateAsync(4, It.IsAny<RecipeFormModel>(), "user-1", false))
                .ReturnsAsync(true);

            var result = await controller.Edit(4, new RecipeFormViewModel());

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal(4, redirect.RouteValues!["id"]);
        }

        [Fact]
        public async Task Delete_WhenUserIsNotAllowed_ReturnsForbid()
        {
            recipeService
                .Setup(s => s.DeleteAsync(8, "user-1", false))
                .ThrowsAsync(new ForbiddenOperationException("No."));

            var result = await controller.Delete(8);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Delete_WhenSuccessful_RedirectsToIndex()
        {
            recipeService.Setup(s => s.DeleteAsync(8, "user-1", false)).ReturnsAsync(true);

            var result = await controller.Delete(8);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }
    }
}
