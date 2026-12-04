using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlateWise.Web.Controllers;
using Xunit;

namespace PlateWise.Tests.ControllerTests
{
    public class AuthorizationCoverageTests
    {
        private static readonly HashSet<string> AnonymousPostActions = new()
    {
        "AccountController.Register",
        "AccountController.Login"
    };

        [Fact]
        public void EveryPostAction_RequiresLogin_UnlessItIsOnTheAllowList()
        {
            var violations = new List<string>();

            var controllers = typeof(HomeController).Assembly
                .GetTypes()
                .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract);

            foreach (var controller in controllers)
            {
                var classIsProtected = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any();

                var postActions = controller
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.GetCustomAttributes<HttpPostAttribute>(inherit: true).Any());

                foreach (var action in postActions)
                {
                    var name = $"{controller.Name}.{action.Name}";
                    var isProtected = classIsProtected || action.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any();
                    var isAnonymous = action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any();

                    if ((!isProtected || isAnonymous) && !AnonymousPostActions.Contains(name))
                    {
                        violations.Add(name);
                    }
                }
            }

            Assert.True(violations.Count == 0, "POST actions open to anonymous users: " + string.Join(", ", violations));
        }
    }
}
