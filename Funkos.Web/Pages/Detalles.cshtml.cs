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

    /// <summary>Veces que ESTE navegador ha visto este Funko (se guarda en una cookie).</summary>
    public int Visitas { get; private set; }

    /// <summary>Una cookie por Funko: "Funkos.Visitas.5", "Funkos.Visitas.7"...</summary>
    private const string PrefijoCookieVisitas = "Funkos.Visitas.";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var cargado = await CargarDatosAsync(cancellationToken);
        if (!cargado)
        {
            return RedirectToPage("./Index");
        }

        // Solo contamos si el Funko existe (si no, ya hemos redirigido arriba).
        // Se cuenta CUALQUIER GET: también la redirección tras "Añadir al carrito" y las recargas (F5).
        ContarVisita();
        return Page();
    }

    /// <summary>
    /// Lee el contador de la cookie, le suma 1 y lo vuelve a guardar en la cookie.
    /// La cookie vive en el navegador: cuenta las visitas de ESTE navegador, no las de todos los usuarios.
    /// </summary>
    private void ContarVisita()
    {
        var nombreCookie = PrefijoCookieVisitas + Id;

        // 1) Lo que ha enviado el navegador en esta petición (null en la primera visita)
        var valorAnterior = Request.Cookies[nombreCookie];

        // 2) Si no existe o alguien la ha cambiado por algo raro ("abc", "-5"), empezamos en 0
        if (!int.TryParse(valorAnterior, out var visitasPrevias) || visitasPrevias < 0)
        {
            visitasPrevias = 0;
        }

        // Guardamos el valor en el modelo: Request.Cookies no verá el nuevo valor hasta la SIGUIENTE petición
        Visitas = visitasPrevias + 1;

        // 3) Guardamos el nuevo valor: la respuesta lleva la cabecera Set-Cookie
        Response.Cookies.Append(nombreCookie, Visitas.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30), // sin Expires se borraría al cerrar el navegador
            HttpOnly = true,                              // JavaScript no puede leerla ni cambiarla
            SameSite = SameSiteMode.Lax                   // igual que la cookie de login de Program.cs
        });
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