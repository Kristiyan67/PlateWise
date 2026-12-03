using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Admin;

namespace PlateWise.Web.Areas.Admin.Controllers
{
    public class CategoriesController : AdminBaseController
    {
        private readonly IAdminCategoryService categoryService;

        public CategoriesController(IAdminCategoryService categoryService)
        {
            this.categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await categoryService.GetAllAsync());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryFormModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(CategoryFormModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await categoryService.CreateAsync(model);

                TempData["Success"] = "The category was created.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(nameof(CategoryFormModel.Name), ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await categoryService.GetForEditAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, CategoryFormModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var updated = await categoryService.UpdateAsync(id, model);

                if (!updated)
                {
                    return NotFound();
                }

                TempData["Success"] = "The category was updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(nameof(CategoryFormModel.Name), ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await categoryService.DeleteAsync(id);

                if (!deleted)
                {
                    return NotFound();
                }

                TempData["Success"] = "The category was deleted.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
