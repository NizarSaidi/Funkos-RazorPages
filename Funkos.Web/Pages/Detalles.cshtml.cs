using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página de solo lectura para consultar los datos de un Funko y añadirlo al carrito.
/// GET /detalles?id=5
/// </summary>
public class Detalles(
    IFunkoService funkoService,
    ICategoriaService categoriaService,
    ProveedorApiService proveedorService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public long Id { get; set; }

    public FunkosDtoResponse? Funko { get; set; }

    public string? NombreCategoria { get; set; }

    public string? NombreProveedor { get; set; }

    [TempData]
    public string? MensajeCarrito { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado)
        {
            return RedirectToPage("./Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAddToCartAsync(CancellationToken cancellationToken)
    {
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado || Funko is null)
        {
            return RedirectToPage("./Index");
        }

        if (Funko.Stock <= 0)
        {
            MensajeCarrito = "No hay stock disponible para este Funko.";
            return RedirectToPage(new { id = Id });
        }

        // Conecta aquí tu servicio o sesión del carrito (ej. carritoService.AddAsync(Funko.Id, 1))
        MensajeCarrito = $"\"{Funko.Name}\" se añadió al carrito.";
        return RedirectToPage(new { id = Id });
    }

    private async Task<bool> CargarDatosAsync(CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(Id, cancellationToken);
        if (result.IsFailure)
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