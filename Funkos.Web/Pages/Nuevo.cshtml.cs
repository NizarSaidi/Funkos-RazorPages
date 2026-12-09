using System.ComponentModel.DataAnnotations;
using Funkos.Dto.Proveedor;
using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Sharedd.Dtos.Categorias;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Service;
using Funkos.Web.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página para crear un Funko nuevo.
/// GET  /nuevo -> muestra el formulario vacío (con los desplegables de categoría y proveedor).
/// POST /nuevo -> valida y llama a POST api/funko.
/// </summary>
[Authorize(Roles = Politicas.RolAdmin)] // Solo administradores pueden modificar el catálogo
public class Nuevo(
    IFunkoService funkoService,
    ICategoriaService categoriaService,
    ProveedorApiService proveedorService) : PageModel
{
    /// <summary>Datos del formulario. Solo se enlaza en POST.</summary>
    [BindProperty]
    public NuevoFunkoInput Input { get; set; } = new();

    /// <summary>Categorías para el desplegable.</summary>
    public List<CategoriaDtoResponse> Categorias { get; set; } = [];

    /// <summary>Proveedores para el desplegable.</summary>
    public List<ProveedorDtoResponse> Proveedores { get; set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await CargarListasAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Validación de DataAnnotations del Input
        if (!ModelState.IsValid)
        {
            await CargarListasAsync(cancellationToken);
            return Page();
        }

        // Modelo del formulario -> DTO que espera el servicio
        var dto = new FunkoCreateDto
        {
            Name = Input.Name.Trim(),
            Precio = Input.Precio,
            Stock = Input.Stock,
            CategoriaId = Input.CategoriaId,
            ProveedorId = Input.ProveedorId,
            Image = Input.Image
        };

        var result = await funkoService.AddAsync(dto, cancellationToken);
        if (result.IsFailure)
        {
            // Error de la API (400, nombre duplicado...) -> se muestra arriba del formulario
            ModelState.AddModelError(string.Empty, result.Error.Message);
            await CargarListasAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    /// <summary>
    /// Carga las categorías y los proveedores de los desplegables.
    /// Hay que llamarlo también al repintar el formulario tras un error,
    /// porque las listas no viajan en el POST.
    /// </summary>
    private async Task CargarListasAsync(CancellationToken cancellationToken)
    {
        var categorias = await categoriaService.GetAllAsync(cancellationToken);
        if (categorias.IsSuccess)
            Categorias = categorias.Value;
        else
            ModelState.AddModelError(string.Empty, categorias.Error.Message);

        var proveedores = await proveedorService.GetAllAsync(cancellationToken);
        if (proveedores.IsSuccess)
            Proveedores = proveedores.Value;
        else
            ModelState.AddModelError(string.Empty, proveedores.Error.Message);
    }

    /// <summary>
    /// Modelo del formulario (mismas reglas que FunkoCreateDto, pero con propiedades
    /// normales para que el model binding de Razor Pages funcione sin problemas).
    /// </summary>
    public class NuevoFunkoInput
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Entre 1 y 100 caracteres")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "El precio es obligatorio")]
        [Range(1, 10000, ErrorMessage = "El precio debe estar entre 1 y 10000 €")]
        public decimal Precio { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo")]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Selecciona una categoría")]
        [Display(Name = "Categoría")]
        public string CategoriaId { get; set; } = string.Empty;

        // El valor lo pone el desplegable: el id de MongoDB del proveedor elegido
        [Required(ErrorMessage = "Selecciona un proveedor")]
        [Display(Name = "Proveedor")]
        public string ProveedorId { get; set; } = string.Empty;

        // Opcional: si no se sube, la API pone la imagen por defecto
        [Display(Name = "Imagen")]
        public IFormFile? Image { get; set; }
    }
}
