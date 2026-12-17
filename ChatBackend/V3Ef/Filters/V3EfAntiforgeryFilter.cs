using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ChatBackend.V3Ef.Filters;

public sealed class V3EfAntiforgeryFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter, IOrderedFilter
{
    public int Order => int.MinValue;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var httpContext = context.HttpContext;
        var authentication = await httpContext.AuthenticateAsync(
            V3EfAuthenticationDefaults.Scheme);
        httpContext.User = authentication.Succeeded && authentication.Principal is not null
            ? authentication.Principal
            : new ClaimsPrincipal(new ClaimsIdentity());

        var request = httpContext.Request;
        if (HttpMethods.IsGet(request.Method)
            || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method)
            || HttpMethods.IsTrace(request.Method))
        {
            return;
        }

        if (!await antiforgery.IsRequestValidAsync(httpContext))
        {
            context.Result = new BadRequestResult();
        }
    }
}
