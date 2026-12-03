using Microsoft.AspNetCore.Mvc;
using PlateWise.Services.Contracts;

namespace PlateWise.Web.Areas.Admin.Controllers
{
    public class DashboardController : AdminBaseController
    {
        private readonly IAdminDashboardService dashboardService;

        public DashboardController(IAdminDashboardService dashboardService)
        {
            this.dashboardService = dashboardService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await dashboardService.GetStatsAsync());
        }
    }
}
