using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Dispatcher.Infrastructure;

public class CsrfFilter : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method))
        {
            return;
        }

        var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            var wantsJson = request.Headers.Accept.ToString().Contains("application/json");
            context.Result = wantsJson
                ? new Microsoft.AspNetCore.Mvc.JsonResult(new { error = "Недействительный CSRF-токен." })
                {
                    StatusCode = StatusCodes.Status400BadRequest
                }
                : new Microsoft.AspNetCore.Mvc.BadRequestResult();
        }
    }
}
