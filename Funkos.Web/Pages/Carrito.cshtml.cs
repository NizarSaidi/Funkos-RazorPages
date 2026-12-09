using Funkos.Service;
using Funkos.Web.Service.Carrito;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página del carrito guardado en sesión con patrón Post-Redirect-Get y TempData.
/// </summary>
[Authorize]
public class CarritoModel(ICarritoService carritoService, IFunkoService funkoService) : PageModel
{
    public IReadOnlyList<LineaCarrito> Lineas { get; private set; } = [];

    public void OnGet() => Lineas = (IReadOnlyList<LineaCarrito>)carritoService.ObtenerLineas();

    public async Task<IActionResult> OnPostAnadirAsync(long id, CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            TempData["Error"] = "El Funko que intentabas añadir ya no existe.";
            return RedirectToPage("/Index");
        }

        var funko = result.Value;
        if (funko.Stock <= 0)
        {
            TempData["Error"] = $"No hay stock disponible de \"{funko.Name}\".";
            return RedirectToPage();
        }

        var linea = carritoService.Agregar(funko);
        TempData["Exito"] = $"\"{linea.Nombre}\" se ha añadido al carrito.";
        return RedirectToPage();
    }

    public IActionResult OnPostQuitarAsync(long id)
    {
        var quitada = carritoService.Quitar(id);

        TempData[quitada ? "Exito" : "Error"] = quitada
            ? "Funko retirado del carrito."
            : "Ese Funko ya no estaba en el carrito.";

        return RedirectToPage();
    }

    public IActionResult OnPostVaciarAsync()
    {
        carritoService.Vaciar();
        TempData["Exito"] = "Carrito vaciado.";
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