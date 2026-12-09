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
/// Página para editar un Funko existente.
/// GET  /editar?id=5  -> carga el Funko de la API y rellena el formulario.
/// POST /editar?id=5  -> valida el formulario y llama a PUT api/funko/5.
/// </summary>
[Authorize(Roles = Politicas.RolAdmin)] // Solo administradores pueden modificar el catálogo
public class Editar(
    IFunkoService funkoService,
    ICategoriaService categoriaService,
    ProveedorApiService proveedorService) : PageModel
{
    /// <summary>Id del Funko, llega por la query string (?id=5) tanto en GET como en POST.</summary>
    [BindProperty(SupportsGet = true)]
    public long Id { get; set; }

    /// <summary>Datos del formulario. Solo se enlaza en POST.</summary>
    [BindProperty]
    public EditarFunkoInput Input { get; set; } = new();

    /// <summary>Categorías para el desplegable.</summary>
    public List<CategoriaDtoResponse> Categorias { get; set; } = [];

    /// <summary>Proveedores para el desplegable.</summary>
    public List<ProveedorDtoResponse> Proveedores { get; set; } = [];

    /// <summary>Imagen actual del Funko (para mostrarla en el formulario).</summary>
    public string? ImagenActual { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(Id, cancellationToken);
        if (result.IsFailure)
        {
            // Si no existe, volvemos al listado
            return RedirectToPage("./Index");
        }

        // Rellenamos el formulario con los datos actuales
        var funko = result.Value;
        Input = new EditarFunkoInput
        {
            Name = funko.Name,
            Precio = funko.Precio,
            Stock = funko.Stock,
            CategoriaId = funko.CategoriaId ?? string.Empty,
            ProveedorId = funko.ProveedorId
        };
        ImagenActual = funko.image;

        await CargarListasAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Si falla la validación (DataAnnotations del Input), repintamos el formulario con los errores
        if (!ModelState.IsValid)
        {
            await CargarListasAsync(cancellationToken);
            return Page();
        }

        // Pasamos del modelo del formulario al DTO que espera el servicio
        var dto = new FunkoUpdateDto
        {
            Id = Id,
            Name = Input.Name.Trim(),
            Precio = Input.Precio,
            Stock = Input.Stock,
            CategoriaId = Input.CategoriaId,
            ProveedorId = Input.ProveedorId,
            Image = Input.Image
        };

        var result = await funkoService.UpdateAsync(Id, dto, cancellationToken);
        if (result.IsFailure)
        {
            // Error de la API (404, 400...) -> lo mostramos arriba del formulario
            ModelState.AddModelError(string.Empty, result.Error.Message);
            await CargarListasAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    /// <summary>
    /// Carga las categorías y los proveedores de los desplegables
    /// (también al repintar tras un error: las listas no viajan en el POST).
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
    /// Modelo del formulario. No usamos FunkoUpdateDto directamente porque tiene
    /// [Url] y [MaxLength] sobre un IFormFile, y al subir una imagen la validación fallaría.
    /// </summary>
    public class EditarFunkoInput
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Entre 1 y 100 caracteres")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "El precio es obligatorio")]
        [Range(1, 10000, ErrorMessage = "El precio debe estar entre 1 y 10000 €")]
        public decimal Precio { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El stock debe ser mayor que 0")]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Selecciona una categoría")]
        [Display(Name = "Categoría")]
        public string CategoriaId { get; set; } = string.Empty;

        // El valor lo pone el desplegable: el id de MongoDB del proveedor elegido
        [Required(ErrorMessage = "Selecciona un proveedor")]
        [Display(Name = "Proveedor")]
        public string ProveedorId { get; set; } = string.Empty;

        // Opcional: si no se sube nada, la API mantiene la imagen actual
        [Display(Name = "Nueva imagen")]
        public IFormFile? Image { get; set; }
    }
}
