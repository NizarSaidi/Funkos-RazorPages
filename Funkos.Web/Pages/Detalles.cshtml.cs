using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Location.culturas;
using Funkos.Web.Service;
using Funkos.Web.Service.Carrito;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página de solo lectura para consultar los datos de un Funko y añadirlo al carrito.
/// GET /detalles?id=5
/// </summary>
public class Detalles(
    IFunkoService funkoService,
    ICategoriaService categoriaService,
    ProveedorApiService proveedorService, 
    ICarritoService carritoService,
    IHtmlLocalizer<SharedResource> localizador) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public long Id { get; set; }
    public FunkosDtoResponse? Funko { get; set; }

    public string? NombreCategoria { get; set; }

    public string? NombreProveedor { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado)
        {
            return RedirectToPage("./Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAnadirAsync(int cantidad = 1, CancellationToken cancellationToken = default)
    {
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado || Funko is null)
        {
            return RedirectToPage("./Index");
        }

        if (Funko.Stock <= 0)
        {
            TempData["Error"] = localizador["stockNoDisponibleFunko"].Value;
            return RedirectToPage(new { id = Id });
        }

        cantidad = Math.Clamp(cantidad, 1, Funko.Stock);
        for (var i = 0; i < cantidad; i++)
        {
            carritoService.Agregar(Funko);
        }
        var plantilla = localizador["unidadesAnadidasCarrito"].Value;

        TempData["Exito"] = string.Format(plantilla, cantidad, Funko.Name);  
        return RedirectToPage(new { id = Id });
    }

    private async Task<bool> CargarDatosAsync(CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(Id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return false;
        }

        Funko = result.Value;

        if (!string.IsNullOrWhiteSpace(Funko.CategoriaId))
        {
            var categorias = await categoriaService.GetAllAsync(cancellationToken);
            if (categorias.IsSuccess)
            {
                NombreCategoria = categorias.Value
                    .FirstOrDefault(c => c.IdY == Funko.CategoriaId)?.Name;
            }
        }

        if (!string.IsNullOrWhiteSpace(Funko.ProveedorId))
        {
            var proveedores = await proveedorService.GetAllAsync(cancellationToken);
            if (proveedores.IsSuccess)
            {
                NombreProveedor = proveedores.Value
                    .FirstOrDefault(p => p.Id == Funko.ProveedorId)?.Name;
            }
        }

        return true;
    }
}