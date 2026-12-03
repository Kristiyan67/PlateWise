using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Common.Constants;
using PlateWise.Web.Areas.Admin.Controllers;
using Xunit;

namespace PlateWise.Tests.ControllerTests.Admin
{
    public class AdminAreaTests
    {
        private static IEnumerable<Type> AdminControllers() =>
            typeof(AdminBaseController).Assembly
                .GetTypes()
                .Where(t => typeof(AdminBaseController).IsAssignableFrom(t) && !t.IsAbstract);

        [Fact]
        public void AllAdminControllers_RequireTheAdministratorRole()
        {
            var controllers = AdminControllers().ToList();

            Assert.NotEmpty(controllers);

            Assert.All(controllers, type =>
            {
                var authorize = type
                    .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                    .Cast<AuthorizeAttribute>()
                    .Single();

                Assert.Equal(RoleNames.Administrator, authorize.Roles);
            });
        }

        [Fact]
        public void AllAdminControllers_BelongToTheAdminArea()
        {
            Assert.All(AdminControllers(), type =>
            {
                var area = type
                    .GetCustomAttributes(typeof(AreaAttribute), inherit: true)
                    .Cast<AreaAttribute>()
                    .Single();

                Assert.Equal("Admin", area.RouteValue);
            });
        }
    }
}
