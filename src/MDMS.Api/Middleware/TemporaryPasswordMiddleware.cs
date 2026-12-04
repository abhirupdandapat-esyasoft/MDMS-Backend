using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Middleware;

public sealed class TemporaryPasswordMiddleware
{
    private readonly RequestDelegate _next;

    public TemporaryPasswordMiddleware(
        RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requiresChange =
            context.Items.TryGetValue(
                "MustChangePassword",
                out var value)
            && value is true;

        var path = context.Request.Path.Value;

        var allowed =
            (HttpMethods.IsGet(context.Request.Method)
                && string.Equals(
                    path,
                    "/api/auth/me",
                    StringComparison.OrdinalIgnoreCase))
            ||
            (HttpMethods.IsPut(context.Request.Method)
                && string.Equals(
                    path,
                    "/api/profile/password",
                    StringComparison.OrdinalIgnoreCase))
            || 
            (HttpMethods.IsGet(context.Request.Method)
                && context.Request.Path.Equals(
                    "/api/auth/session",
                    StringComparison.OrdinalIgnoreCase))
            || 
            (HttpMethods.IsPost(context.Request.Method)
                &&(context.Request.Path.Equals("/api/auth/session/activity",StringComparison.OrdinalIgnoreCase)
            ||context.Request.Path.Equals(
            "/api/auth/logout",
            StringComparison.OrdinalIgnoreCase)));

        if (requiresChange
            && context.User.Identity?.IsAuthenticated == true
            && !allowed)
        {
            context.Response.StatusCode = 403;

            await context.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = 403,
                    Title = "Password change required",
                    Detail =
                        "Change your temporary password before continuing."
                });

            return;
        }

        await _next(context);
    }
}