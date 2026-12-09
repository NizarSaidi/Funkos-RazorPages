using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página a la que el middleware de cookies redirige cuando el usuario tiene sesión
/// pero no el rol necesario (403).
/// </summary>
[AllowAnonymous]
public class AccesoDenegado : PageModel
{
    public void OnGet()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
    }
}
