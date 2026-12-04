using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Reviews;
using PlateWise.Web.Notifications;

namespace PlateWise.Web.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly IReviewService reviewService;
        private readonly IActivityNotifier activityNotifier;

        public ReviewsController(IReviewService reviewService, IActivityNotifier activityNotifier)
        {
            this.reviewService = reviewService;
            this.activityNotifier = activityNotifier;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private bool IsAdministrator => User.IsInRole(RoleNames.Administrator);

        [HttpPost]
        public async Task<IActionResult> Create(int recipeId, [Bind(Prefix = "Form")] ReviewFormModel model)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please check your review and try again.";

                return RedirectToRecipe(recipeId);
            }

            try
            {
                await reviewService.CreateAsync(recipeId, userId, model);
                await activityNotifier.ReviewAddedAsync(recipeId, userId, model.Rating);

                TempData["Success"] = "Thanks! Your review was added.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToRecipe(recipeId);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            try
            {
                var recipeId = await reviewService.DeleteAsync(id, userId, IsAdministrator);

                if (recipeId == null)
                {
                    return NotFound();
                }

                TempData["Success"] = "The review was deleted.";
                return RedirectToRecipe(recipeId.Value);
            }
            catch (ForbiddenOperationException)
            {
                return Forbid();
            }
        }

        private IActionResult RedirectToRecipe(int recipeId) =>
            RedirectToAction("Details", "Recipes", new { id = recipeId }, "reviews");
    }
}
