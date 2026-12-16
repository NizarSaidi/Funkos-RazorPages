using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages.location;

public class IdiomaModel : PageModel
{
    private static readonly HashSet<string> CulturasSoportadas = new(StringComparer.OrdinalIgnoreCase)
    {
        "es-ES",
        "en-US",
        "ka-GE"
    };

    public IActionResult OnPost(string? cultura, string? returnUrl = null)
        => GuardarCulturaYRedirigir(cultura, returnUrl);

    public IActionResult OnGet(string? lang, string? returnUrl = null)
        => GuardarCulturaYRedirigir(lang, returnUrl);

    private IActionResult GuardarCulturaYRedirigir(string? valorCultura, string? returnUrl)
    {
        var seleccionada = !string.IsNullOrWhiteSpace(valorCultura) && CulturasSoportadas.Contains(valorCultura)
            ? valorCultura
            : "es";

        var cultura = CultureInfo.GetCultureInfo(seleccionada);

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultura)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Index");
    }
}