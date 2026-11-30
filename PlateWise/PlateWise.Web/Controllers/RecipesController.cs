using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.ViewModels.Recipes;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Controllers;

public class RecipesController : Controller
{
    private readonly IRecipeService recipeService;
    private readonly ICategoryService categoryService;
    private readonly IIngredientService ingredientService;

    public RecipesController(
        IRecipeService recipeService,
        ICategoryService categoryService,
        IIngredientService ingredientService)
    {
        this.recipeService = recipeService;
        this.categoryService = categoryService;
        this.ingredientService = ingredientService;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAdministrator => User.IsInRole(RoleNames.Administrator);

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RecipeFilterModel filter)
    {
        if (!ModelState.IsValid)
        {
            ModelState.Clear();
            filter = new RecipeFilterModel();
        }

        var result = await recipeService.GetAllAsync(filter);

        var model = new RecipeListViewModel
        {
            Filter = filter,
            Result = result,
            Categories = await categoryService.GetAllAsync(),
            Paging = BuildPaging(filter, result)
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var recipe = await recipeService.GetDetailsAsync(id);

        if (recipe == null)
        {
            return NotFound();
        }

        return View(recipe);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Create()
    {
        var model = new RecipeFormViewModel();

        model.Ingredients.Add(new RecipeIngredientInputModel());

        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create(RecipeFormViewModel model)
    {
        var userId = CurrentUserId;

        if (userId == null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        try
        {
            var id = await recipeService.CreateAsync(model, userId);

            TempData["Success"] = "Your recipe was created.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateOptionsAsync(model);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;

        if (userId == null)
        {
            return Challenge();
        }

        try
        {
            var form = await recipeService.GetForEditAsync(id, userId, IsAdministrator);

            if (form == null)
            {
                return NotFound();
            }

            var model = RecipeFormViewModel.FromModel(form, id);
            await PopulateOptionsAsync(model);
            return View(model);
        }
        catch (ForbiddenOperationException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Edit(int id, RecipeFormViewModel model)
    {
        var userId = CurrentUserId;

        if (userId == null)
        {
            return Challenge();
        }

        model.RecipeId = id;

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        try
        {
            var updated = await recipeService.UpdateAsync(id, model, userId, IsAdministrator);

            if (!updated)
            {
                return NotFound();
            }

            TempData["Success"] = "The recipe was updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ForbiddenOperationException)
        {
            return Forbid();
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateOptionsAsync(model);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId;

        if (userId == null)
        {
            return Challenge();
        }

        try
        {
            var deleted = await recipeService.DeleteAsync(id, userId, IsAdministrator);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["Success"] = "The recipe was deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (ForbiddenOperationException)
        {
            return Forbid();
        }
    }

    private async Task PopulateOptionsAsync(RecipeFormViewModel model)
    {
        var categories = await categoryService.GetAllAsync();

        model.Categories = categories
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();

        model.IngredientOptions = await ingredientService.GetAllAsync();
    }

    private static PagingModel BuildPaging(RecipeFilterModel filter, PaginatedResult<RecipeCardModel> result)
    {
        var routeValues = new Dictionary<string, string>();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            routeValues["search"] = filter.Search.Trim();
        }

        if (filter.CategoryId.HasValue)
        {
            routeValues["categoryId"] = filter.CategoryId.Value.ToString();
        }

        if (filter.Difficulty.HasValue)
        {
            routeValues["difficulty"] = ((int)filter.Difficulty.Value).ToString();
        }

        if (filter.MaxMinutes.HasValue)
        {
            routeValues["maxMinutes"] = filter.MaxMinutes.Value.ToString();
        }

        if (filter.Sort != RecipeSorting.Newest)
        {
            routeValues["sort"] = ((int)filter.Sort).ToString();
        }

        return new PagingModel
        {
            CurrentPage = result.Page,
            TotalPages = result.TotalPages,
            Action = nameof(Index),
            RouteValues = routeValues
        };
    }
}