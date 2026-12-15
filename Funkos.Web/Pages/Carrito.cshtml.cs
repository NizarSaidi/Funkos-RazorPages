using Funkos.Service;
using Funkos.Web.Location.culturas;
using Funkos.Web.Service.Carrito;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página del carrito guardado en sesión con patrón Post-Redirect-Get y TempData.
/// </summary>
[Authorize]
public class CarritoModel(ICarritoService carritoService, IFunkoService funkoService, IHtmlLocalizer<SharedResource> localizador) : PageModel
{
    public IReadOnlyList<LineaCarrito> Lineas { get; private set; } = [];

    public void OnGet() => Lineas = (IReadOnlyList<LineaCarrito>)carritoService.ObtenerLineas();

    public async Task<IActionResult> OnPostAnadirAsync(long id, CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            TempData["Error"] = localizador["funkoNoExiste"].Value;
            return RedirectToPage("/Index");
        }

        var funko = result.Value;
        if (funko.Stock <= 0)
        {
            TempData["Error"] = localizador["sinStock", funko.Name].Value;
            return RedirectToPage();
        }

        var linea = carritoService.Agregar(funko);
        TempData["Exito"] = localizador[linea.Nombre, "anadidoC"].Value;;
        return RedirectToPage();
    }

    public IActionResult OnPostQuitarAsync(long id)
    {
        var quitada = carritoService.Quitar(id);

        TempData[quitada ? "Exito" : "Error"] = quitada
            ? localizador["funkoRetirado"].Value
            : localizador["funkoSinCarrito"].Value;

        return RedirectToPage();
    }

    public IActionResult OnPostVaciarAsync()
    {
        carritoService.Vaciar();
        TempData["Exito"] = localizador["carritoVaciado"].Value;
        return RedirectToPage();
    }
}
public class LineaCarrito
{
    public long FunkoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int Cantidad { get; set; }
    public int StockMaximo { get; set; }

    public decimal Subtotal => Precio * Cantidad;
}