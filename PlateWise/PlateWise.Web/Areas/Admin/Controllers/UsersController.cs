using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Web.Areas.Admin.ViewModels;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Areas.Admin.Controllers
{
    public class UsersController : AdminBaseController
    {
        private const int PageSize = 15;
        private const int SearchMaxLength = 100;

        private readonly IAdminUserService userService;

        public UsersController(IAdminUserService userService)
        {
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            search = search?.Trim();

            if (search?.Length > SearchMaxLength)
            {
                search = search[..SearchMaxLength];
            }

            var result = await userService.GetUsersAsync(search, page, PageSize);

            var routeValues = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(search))
            {
                routeValues["search"] = search;
            }

            var model = new AdminUserListViewModel
            {
                Search = search,
                CurrentUserId = CurrentUserId,
                Result = result,
                Paging = new PagingModel
                {
                    Area = "Admin",
                    Controller = "Users",
                    Action = nameof(Index),
                    CurrentPage = result.Page,
                    TotalPages = result.TotalPages,
                    RouteValues = routeValues
                }
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SetAdministrator(string id, bool isAdministrator)
        {
            var actingUserId = CurrentUserId;

            if (actingUserId == null)
            {
                return Challenge();
            }

            try
            {
                var changed = await userService.SetAdministratorAsync(id, isAdministrator, actingUserId);

                if (!changed)
                {
                    return NotFound();
                }

                TempData["Success"] = isAdministrator
                    ? "The user is now an administrator."
                    : "Administrator rights were removed.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
