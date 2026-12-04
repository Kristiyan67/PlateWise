using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Web.Controllers;
using PlateWise.Web.ViewModels.Shared;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class ErrorControllerTests
    {
        [Theory]
        [InlineData(404, "NotFound", 404)]
        [InlineData(500, "ServerError", 500)]
        [InlineData(403, "Generic", 403)]
        [InlineData(400, "Generic", 400)]
        [InlineData(200, "NotFound", 404)]
        [InlineData(9999, "NotFound", 404)]
        public void Index_PicksTheRightViewAndStatusCode(int requested, string expectedView, int expectedStatus)
        {
            var httpContext = new DefaultHttpContext();
            var controller = new ErrorController
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext }
            };

            var result = controller.Index(requested);

            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal(expectedView, view.ViewName);
            Assert.Equal(expectedStatus, httpContext.Response.StatusCode);

            var model = Assert.IsType<ErrorPageViewModel>(view.Model);
            Assert.Equal(expectedStatus, model.StatusCode);
            Assert.False(string.IsNullOrWhiteSpace(model.RequestId));
        }
    }
}
