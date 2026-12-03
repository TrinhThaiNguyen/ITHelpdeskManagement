
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class ErrorController : Controller
{
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpGet]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }


    public IActionResult ServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();
    }


    public IActionResult General(int statusCode = 500)
    {
        Response.StatusCode = statusCode;

        return statusCode switch
        {
            403 => View("AccessDenied"),
            404 => View("NotFound"),
            500 => View("ServerError"),
            _ => View("General")
        };
    }
}
