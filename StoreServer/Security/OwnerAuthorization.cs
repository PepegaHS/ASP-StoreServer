using Microsoft.AspNetCore.Authorization;
namespace StoreServer.Security;

public record OwnedResource(int UserId);
public class OwnerRequirement : IAuthorizationRequirement
{
}
public class OwnerHandler : AuthorizationHandler<OwnerRequirement, OwnedResource>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, OwnerRequirement requirement, OwnedResource resource)
    {
        if (context.User.IsInRole("Admin") || (context.User.IsInRole("User") && context.User.FindFirst("sub")?.Value == resource.UserId.ToString()))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
