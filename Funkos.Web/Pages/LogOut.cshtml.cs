using Funkos.Web.Location.culturas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Cierre de sesión. Se hace por POST (con token antiforgery) para que ningún enlace
/// o imagen de otra web pueda cerrar la sesión del usuario (CSRF).
/// GET /LogOut muestra una confirmación; POST /LogOut borra la cookie.
/// </summary>
[AllowAnonymous]
public class LogOut(IHtmlLocalizer<SharedResource> localizador) : PageModel
{
    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/Index");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Exito"] = localizador["sesionCerrada"].Value;
        return RedirectToPage("/Index");
    }
}
