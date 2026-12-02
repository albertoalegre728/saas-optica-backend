using Microsoft.AspNetCore.Authorization;

namespace Optica.Api.Security;

public class OrganizacionScopeHandler : AuthorizationHandler<OrganizacionScopeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrganizacionScopeRequirement requirement)
    {
        var tieneScope = context.User.HasClaim(c => c.Type == "scope" && c.Value == "organizacion");
        var organizacionClaim = context.User.FindFirst("organizacion_id")?.Value;

        if (!tieneScope || !int.TryParse(organizacionClaim, out var organizacionId))
        {
            return Task.CompletedTask;
        }

        if (context.Resource is not HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        var organizacionRuta = httpContext.Request.RouteValues["organizacionId"]?.ToString();

        if (!string.IsNullOrWhiteSpace(organizacionRuta) &&
            (!int.TryParse(organizacionRuta, out var organizacionIdRuta) ||
             organizacionIdRuta != organizacionId))
        {
            return Task.CompletedTask;
        }

        context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
