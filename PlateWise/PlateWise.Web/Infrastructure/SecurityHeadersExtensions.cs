namespace PlateWise.Web.Infrastructure
{
    public static class SecurityHeadersExtensions
    {
        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                var headers = context.Response.Headers;

                headers["X-Content-Type-Options"] = "nosniff";

                headers["X-Frame-Options"] = "DENY";

                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

                headers["Content-Security-Policy"] =
                    "base-uri 'self'; object-src 'none'; frame-ancestors 'none'; form-action 'self'";

                await next();
            });
        }
    }
}
