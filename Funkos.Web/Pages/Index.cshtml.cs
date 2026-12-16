using Funkos.Models;
using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Sharedd.Dtos.Funkos;
using Microsoft.AspNetCore.Mvc;
using CSharpFunctionalExtensions;
using Funkos.Sharedd.Dtos.Categorias;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Funkos.Web.Auth;
using Funkos.Web.Location.culturas;
using Funkos.Web.Service.Carrito;
using Microsoft.AspNetCore.Mvc.Localization;

namespace Funkos.Web.Pages;

public class IndexModel(IFunkoService funkoService, ICategoriaService categoriaService, IHtmlLocalizer<SharedResource> localizador, ICarritoService carritoService) : PageModel
{
    /*
     * En cada página Razor traducimos los GET y POST a los verbos de la API. EJ: aquí en Index, con listado y borrado de funkos:
        OnGetAsync() llama a apiService.GetAllAsync().
        OnPostDeleteAsync(id) llama a apiService.DeleteAsync(id) y hace return RedirectToPage();.
     */
    
  // Enlace de parámetros desde la query string (GET)
    [BindProperty(SupportsGet = true)]
    public FunkoFilterDto Filtro { get; set; } = new();

    public List<FunkosDtoResponse> Funkos { get; set; } = [];
    
    public long Id { get; set; }
    public FunkosDtoResponse? Funko { get; set; }
    public List<CategoriaDtoResponse> Categorias { get; set; } = [];

    public int TotalCount { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }


    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // Normalizar valores por defecto en el primer acceso
        PageSize = Math.Clamp(Filtro.Size <= 0 ? 5 : Filtro.Size, 1, 100);
        CurrentPage = Math.Max(Filtro.Page, 0);

        Filtro.Size = PageSize;
        Filtro.Page = CurrentPage;

        // Cargar categorías para los botones de filtro
        var result = await categoriaService.GetAllAsync(cancellationToken);
        if (result.IsSuccess)
        {
            Categorias = result.Value.ToList();
        }
        else
        {
            ModelState.AddModelError(string.Empty, result.Error.Message);
        }
        
        // Ejecutar búsqueda paginada con el DTO
        var funkosResult = await funkoService.FindAllPagedAsync(Filtro, cancellationToken);
        
        if (funkosResult.IsSuccess)
        {
            // Ajust3 de los nombres
            Funkos = funkosResult.Value.Items.ToList();
            TotalCount = funkosResult.Value.TotalCount;
            TotalPages = TotalCount > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        }
        else
        {
            ModelState.AddModelError(string.Empty, funkosResult.Error.Message);
        }
        if (!string.IsNullOrWhiteSpace(Filtro.Name))
        {
            Filtro.Name = Filtro.Name.Trim();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, int cantidad = 1, CancellationToken cancellationToken = default)
    {
        // El listado es público, pero borrar Funkos es solo para Admin.
        // [Authorize] no se puede poner en un handler concreto de Razor Pages, así que se comprueba aquí.
        if (!User.IsInRole(Politicas.RolAdmin))
        {
            return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();
        }

        var result = await funkoService.DeleteAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            // TempData sobrevive a UNA redirección: así el Index puede mostrar el error tras el redirect
            TempData["Error"] = localizador["noEliminado"].Value + $"{id}: {result.Error.Message}";
        }
        // Preserva los filtros actuales al redirigir tras borrar
        return RedirectToPage("./Index", new
        {
            Filtro.Name,
            Filtro.Categoria,
            Filtro.PrecioMin,
            Filtro.PrecioMax,
            Filtro.StockMin,
            Filtro.IsDeleted,
            Filtro.SortBy,
            Filtro.Direction,
            Filtro.Page,
            Filtro.Size
        });
    }
    
    public async Task<IActionResult> OnPostAnadirAsync(long id, int cantidad = 1, CancellationToken cancellationToken = default)
    {
        Id = id;
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado || Funko is null)
        {
            return RedirectToPage("./Index");
        }

        if (Funko.Stock <= 0)
        {
            TempData["Error"] = localizador["stockNoDisponibleFunko"].Value;
            return RedirectToPage("./Index");
        }

        cantidad = Math.Clamp(cantidad, 1, Funko.Stock);
        for (var i = 0; i < cantidad; i++)
        {
            carritoService.Agregar(Funko);
        }
        var plantilla = localizador["unidadesAnadidasCarrito"].Value;

        TempData["Exito"] = string.Format(plantilla, cantidad, Funko.Name);  
        
        return RedirectToPage("./Index", new
        {
            Filtro.Name,
            Filtro.Categoria,
            Filtro.PrecioMin,
            Filtro.PrecioMax,
            Filtro.StockMin,
            Filtro.IsDeleted,
            Filtro.SortBy,
            Filtro.Direction,
            Filtro.Page,
            Filtro.Size
        });
    }
    
    private async Task<bool> CargarDatosAsync(CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(Id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return false;
        }

        Funko = result.Value;

        return true;
    }
}