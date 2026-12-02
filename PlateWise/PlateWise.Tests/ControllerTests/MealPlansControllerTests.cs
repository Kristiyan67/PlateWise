using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.MealPlans;
using PlateWise.Services.Models.Shared;
using PlateWise.Tests.Helpers;
using PlateWise.Web.Controllers;
using PlateWise.Web.ViewModels.MealPlans;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class MealPlansControllerTests
    {
        private readonly Mock<IMealPlanService> mealPlanService = new();
        private readonly MealPlansController controller;

        public MealPlansControllerTests()
        {
            controller = new MealPlansController(mealPlanService.Object);
            ControllerTestHelper.AttachUser(controller);
        }

        [Fact]
        public async Task Index_ReturnsViewWithUsersPlans()
        {
            mealPlanService
                .Setup(s => s.GetUserPlansAsync("user-1"))
                .ReturnsAsync(new List<MealPlanSummaryModel> { new() { Id = 1, Name = "Week" } });

            var result = await controller.Index();

            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IReadOnlyList<MealPlanSummaryModel>>(view.Model);
            Assert.Single(model);
        }

        [Fact]
        public async Task Create_WithValidModel_RedirectsToDetailsOfNewPlan()
        {
            mealPlanService
                .Setup(s => s.CreateAsync("user-1", It.IsAny<MealPlanFormModel>()))
                .ReturnsAsync(12);

            var result = await controller.Create(new MealPlanFormModel { Name = "Week" });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal(12, redirect.RouteValues!["id"]);
        }

        [Fact]
        public async Task Create_WithInvalidModelState_ReturnsViewAndDoesNotCallService()
        {
            controller.ModelState.AddModelError("Name", "Required");

            var result = await controller.Create(new MealPlanFormModel());

            Assert.IsType<ViewResult>(result);
            mealPlanService.Verify(
                s => s.CreateAsync(It.IsAny<string>(), It.IsAny<MealPlanFormModel>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_WhenBusinessRuleFails_ReturnsViewWithModelError()
        {
            mealPlanService
                .Setup(s => s.CreateAsync("user-1", It.IsAny<MealPlanFormModel>()))
                .ThrowsAsync(new BusinessRuleException("Please choose a valid start date."));

            var result = await controller.Create(new MealPlanFormModel { Name = "Week" });

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Details_ForMissingPlan_ReturnsNotFound()
        {
            mealPlanService
                .Setup(s => s.GetDetailsAsync(5, "user-1"))
                .ReturnsAsync((MealPlanDetailsModel?)null);

            var result = await controller.Details(5);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Details_ReturnsViewWithPlanAndRecipeOptions()
        {
            mealPlanService
                .Setup(s => s.GetDetailsAsync(5, "user-1"))
                .ReturnsAsync(new MealPlanDetailsModel { Id = 5, Name = "Week", StartDate = new DateOnly(2026, 12, 7) });
            mealPlanService
                .Setup(s => s.GetRecipeOptionsAsync())
                .ReturnsAsync(new List<LookupItemModel> { new() { Id = 3, Name = "Banitsa" } });

            var result = await controller.Details(5);

            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<MealPlanDetailsViewModel>(view.Model);
            Assert.Equal(new DateOnly(2026, 12, 7), model.Form.Date);
            Assert.Single(model.RecipeOptions);
        }

        [Fact]
        public async Task AddEntry_WithInvalidModelState_ShowsFirstErrorAndSkipsService()
        {
            controller.ModelState.AddModelError("Form.Servings", "Servings must be between 1 and 50.");

            var result = await controller.AddEntry(5, new MealPlanEntryFormModel());

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Servings must be between 1 and 50.", controller.TempData["Error"]);
            mealPlanService.Verify(
                s => s.AddEntryAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<MealPlanEntryFormModel>()),
                Times.Never);
        }

        [Fact]
        public async Task AddEntry_WhenPlanIsNotFound_ReturnsNotFound()
        {
            mealPlanService
                .Setup(s => s.AddEntryAsync(5, "user-1", It.IsAny<MealPlanEntryFormModel>()))
                .ReturnsAsync(false);

            var result = await controller.AddEntry(5, new MealPlanEntryFormModel());

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task AddEntry_WhenBusinessRuleFails_ShowsErrorMessage()
        {
            mealPlanService
                .Setup(s => s.AddEntryAsync(5, "user-1", It.IsAny<MealPlanEntryFormModel>()))
                .ThrowsAsync(new BusinessRuleException("This recipe is already planned for that meal."));

            var result = await controller.AddEntry(5, new MealPlanEntryFormModel());

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
            Assert.Equal("This recipe is already planned for that meal.", controller.TempData["Error"]);
        }

        [Fact]
        public async Task AddEntry_WhenSuccessful_RedirectsWithSuccessMessage()
        {
            mealPlanService
                .Setup(s => s.AddEntryAsync(5, "user-1", It.IsAny<MealPlanEntryFormModel>()))
                .ReturnsAsync(true);

            var result = await controller.AddEntry(5, new MealPlanEntryFormModel());

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(5, redirect.RouteValues!["id"]);
            Assert.NotNull(controller.TempData["Success"]);
        }

        [Fact]
        public async Task RemoveEntry_WhenNotFound_ReturnsNotFound()
        {
            mealPlanService.Setup(s => s.RemoveEntryAsync(5, 9, "user-1")).ReturnsAsync(false);

            var result = await controller.RemoveEntry(5, 9);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task RemoveEntry_WhenSuccessful_RedirectsToDetails()
        {
            mealPlanService.Setup(s => s.RemoveEntryAsync(5, 9, "user-1")).ReturnsAsync(true);

            var result = await controller.RemoveEntry(5, 9);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Details", redirect.ActionName);
        }

        [Fact]
        public async Task Delete_WhenNotFound_ReturnsNotFound()
        {
            mealPlanService.Setup(s => s.DeleteAsync(5, "user-1")).ReturnsAsync(false);

            var result = await controller.Delete(5);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_WhenSuccessful_RedirectsToIndex()
        {
            mealPlanService.Setup(s => s.DeleteAsync(5, "user-1")).ReturnsAsync(true);

            var result = await controller.Delete(5);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }

        [Fact]
        public async Task ShoppingList_ForMissingPlan_ReturnsNotFound()
        {
            mealPlanService
                .Setup(s => s.GetShoppingListAsync(5, "user-1"))
                .ReturnsAsync((ShoppingListModel?)null);

            var result = await controller.ShoppingList(5);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task ShoppingList_ReturnsViewWithList()
        {
            mealPlanService
                .Setup(s => s.GetShoppingListAsync(5, "user-1"))
                .ReturnsAsync(new ShoppingListModel { PlanId = 5, PlanName = "Week" });

            var result = await controller.ShoppingList(5);

            var view = Assert.IsType<ViewResult>(result);
            Assert.IsType<ShoppingListModel>(view.Model);
        }
    }
}
