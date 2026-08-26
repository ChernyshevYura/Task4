using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Task4.Data;

namespace Task4.Middleware;

public class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public ActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ApplicationDbContext dbContext)
    {
        var endpointAllowsAnonymousAccess = context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

        if (context.User.Identity?.IsAuthenticated == true && !endpointAllowsAnonymousAccess)
        {
            var hasValidUserId = int.TryParse(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId);
            var userIsActive = hasValidUserId && await dbContext.Users
                .AnyAsync(
                    user => user.Id == userId && !user.IsBlocked,
                    context.RequestAborted);

            if (!userIsActive)
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                context.Response.Redirect("/Account/Login?sessionEnded=true");
                return;
            }
        }

        await _next(context);
    }
}
