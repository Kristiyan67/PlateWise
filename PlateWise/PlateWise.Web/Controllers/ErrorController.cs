using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Controllers
{
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public class ErrorController : Controller
    {
        [Route("Error/{statusCode:int}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Index(int statusCode)
        {
            if (statusCode < 400 || statusCode > 599)
            {
                statusCode = 404;
            }

            Response.StatusCode = statusCode;

            var model = new ErrorPageViewModel
            {
                StatusCode = statusCode,
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            };

            return statusCode switch
            {
                404 => View("NotFound", model),
                500 => View("ServerError", model),
                _ => View("Generic", model)
            };
        }
    }
}
