using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;

namespace PlateWise.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = RoleNames.Administrator)]
    public abstract class AdminBaseController : Controller
    {
        protected string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
