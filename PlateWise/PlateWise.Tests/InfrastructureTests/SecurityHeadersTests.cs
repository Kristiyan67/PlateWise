using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PlateWise.Web.Infrastructure;
using Xunit;

namespace PlateWise.Tests.InfrastructureTests
{
    public class SecurityHeadersTests
    {
        [Fact]
        public async Task UseSecurityHeaders_AddsProtectiveHeadersToEveryResponse()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSecurityHeaders();
            var pipeline = app.Build();
            var context = new DefaultHttpContext();

            await pipeline(context);

            Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
            Assert.Equal("DENY", context.Response.Headers["X-Frame-Options"]);
            Assert.Contains("frame-ancestors 'none'", context.Response.Headers["Content-Security-Policy"].ToString());
            Assert.False(string.IsNullOrEmpty(context.Response.Headers["Referrer-Policy"]));
        }
    }
}
