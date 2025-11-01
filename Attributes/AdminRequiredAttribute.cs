using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MatchPlatformApi.Services;
using System.Security.Claims;

namespace MatchPlatformApi.Attributes;

public class AdminRequiredAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userService = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
        
        var userIdClaim = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (!int.TryParse(userIdClaim, out var userId))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Invalid token" });
            return;
        }

        var isAdmin = await userService.IsUserAdminAsync(userId);
        
        if (!isAdmin)
        {
            context.Result = new ForbidResult("Only administrators can access this resource");
            return;
        }

        await next();
    }
}
