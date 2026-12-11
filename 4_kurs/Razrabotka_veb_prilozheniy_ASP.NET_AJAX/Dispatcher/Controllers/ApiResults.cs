using Dispatcher.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Dispatcher.Controllers;

public static class ApiResults
{
    public static ActionResult ToActionResult(
        ControllerBase controller, object? result, string? error, bool forbidden)
    {
        if (forbidden)
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (error != null)
        {
            return controller.Problem(
                detail: error,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Невалидные данные");
        }

        if (result == null)
        {
            return controller.NotFound();
        }

        return controller.Ok(result);
    }

    public static IActionResult ToDeleteResult(ControllerBase controller, bool deleted, bool forbidden)
    {
        if (forbidden)
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden);
        }

        return deleted ? controller.NoContent() : controller.NotFound();
    }
}
