using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.MealPlans;
using PlateWise.Web.ViewModels.MealPlans;

namespace PlateWise.Web.Controllers
{
    [Authorize]
    public class MealPlansController : Controller
    {
        private readonly IMealPlanService mealPlanService;

        public MealPlansController(IMealPlanService mealPlanService)
        {
            this.mealPlanService = mealPlanService;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var plans = await mealPlanService.GetUserPlansAsync(userId);
            return View(plans);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new MealPlanFormModel { StartDate = DateOnly.FromDateTime(DateTime.Today) });
        }

        [HttpPost]
        public async Task<IActionResult> Create(MealPlanFormModel model)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var id = await mealPlanService.CreateAsync(userId, model);

                TempData["Success"] = "Your meal plan was created.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var plan = await mealPlanService.GetDetailsAsync(id, userId);

            if (plan == null)
            {
                return NotFound();
            }

            var recipes = await mealPlanService.GetRecipeOptionsAsync();

            var model = new MealPlanDetailsViewModel
            {
                Plan = plan,
                Form = new MealPlanEntryFormModel { Date = plan.StartDate },
                RecipeOptions = recipes
                    .Select(r => new SelectListItem(r.Name, r.Id.ToString()))
                    .ToList()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AddEntry(int id, [Bind(Prefix = "Form")] MealPlanEntryFormModel model)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = FirstModelError();
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var added = await mealPlanService.AddEntryAsync(id, userId, model);

                if (!added)
                {
                    return NotFound();
                }

                TempData["Success"] = "The meal was added to your plan.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveEntry(int id, int entryId)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var removed = await mealPlanService.RemoveEntryAsync(id, entryId, userId);

            if (!removed)
            {
                return NotFound();
            }

            TempData["Success"] = "The meal was removed from your plan.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var deleted = await mealPlanService.DeleteAsync(id, userId);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["Success"] = "The meal plan was deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ShoppingList(int id)
        {
            var userId = CurrentUserId;

            if (userId == null)
            {
                return Challenge();
            }

            var list = await mealPlanService.GetShoppingListAsync(id, userId);

            if (list == null)
            {
                return NotFound();
            }

            return View(list);
        }

        private string FirstModelError() =>
            ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
            ?? "Please check the form and try again.";
    }
}
