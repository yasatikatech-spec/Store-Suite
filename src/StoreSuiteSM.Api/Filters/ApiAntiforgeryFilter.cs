using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace StoreSuiteSM.Api.Filters;

public sealed class ApiAntiforgeryFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return;
        }

        context.Result = new BadRequestObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid anti-forgery token",
            Detail = "Fetch a new anti-forgery token and include it in the X-XSRF-TOKEN header.",
            Instance = context.HttpContext.Request.Path
        });
    }
}
