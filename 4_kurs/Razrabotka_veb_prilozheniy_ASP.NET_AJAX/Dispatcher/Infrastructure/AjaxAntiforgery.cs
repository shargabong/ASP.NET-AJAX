using Microsoft.AspNetCore.Antiforgery;

namespace Dispatcher.Infrastructure;

public static class AjaxAntiforgery
{
    public static async Task<bool> IsValidAsync(HttpContext context)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();

        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }
}
