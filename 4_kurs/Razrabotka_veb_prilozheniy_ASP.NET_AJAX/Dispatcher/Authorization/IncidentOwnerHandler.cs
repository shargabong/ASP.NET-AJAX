using Dispatcher.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace Dispatcher.Authorization;

public class IncidentOwnerRequirement : IAuthorizationRequirement
{
}

// Доступ: админ, автор инцидента или владелец сервиса
public class IncidentOwnerHandler : AuthorizationHandler<IncidentOwnerRequirement, Incident>
{
    private readonly UserManager<AppUser> _userManager;

    public IncidentOwnerHandler(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        IncidentOwnerRequirement requirement,
        Incident resource)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        if (context.User.IsInRole(AppRoles.Admin))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = _userManager.GetUserId(context.User);
        if (string.IsNullOrEmpty(userId))
        {
            return Task.CompletedTask;
        }

        if (resource.CreatedById == userId)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (resource.Service != null && resource.Service.OwnerId == userId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
