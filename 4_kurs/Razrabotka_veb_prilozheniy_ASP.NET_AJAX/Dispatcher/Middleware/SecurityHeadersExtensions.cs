namespace Dispatcher.Middleware;

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            var path = context.Request.Path;

            var isStatic = path.StartsWithSegments("/lib") || path.StartsWithSegments("/css")
                || path.StartsWithSegments("/js") || path.StartsWithSegments("/favicon.ico");
            var isHubs = path.StartsWithSegments("/hubs");

            if (!isStatic)
            {
                headers["Content-Security-Policy"] =
                    "default-src 'self'; " +
                    "script-src 'self'; " +
                    "style-src 'self' 'unsafe-inline'; " +
                    "img-src 'self' data:; " +
                    "font-src 'self'; " +
                    "connect-src 'self'; " +
                    "frame-ancestors 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self';";

                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
                headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
            }

            if (isHubs)
            {
                headers["Cache-Control"] = "no-store, no-cache";
            }

            await next();
        });
    }
}
