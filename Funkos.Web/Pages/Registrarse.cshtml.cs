using System.ComponentModel.DataAnnotations;
using Funkos.Dto.Usuario;
using Funkos.Errors;
using Funkos.Service.Usuario;
using Funkos.Web.Auth;
using Funkos.Web.Location.culturas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Registro público: cualquiera sin sesión puede crearse una cuenta.
/// La cuenta se crea SIEMPRE con rol User y, al terminar, se inicia sesión automáticamente.
/// </summary>
[AllowAnonymous]
public class Registrarse(IUsuarioService usuarioService, ILogger<Registrarse> logger, IHtmlLocalizer<SharedResource> localizador) : PageModel
{
    /// <summary>Solo estos campos se enlazan desde el formulario: no hay Id ni Rol (asignación masiva).</summary>
    [BindProperty]
    public RegistroInput Input { get; set; } = new();

    public IActionResult OnGet()
    {
        // Si ya tiene sesión, no tiene sentido registrarse
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");

        if (!ModelState.IsValid) return Page();

        try
        {
            var resultado = await usuarioService.RegistrarAsync(new UsuarioCreateDto
            {
                Nombre = Input.Nombre,
                Apellido = Input.Apellido,
                Email = Input.Email,
                Password = Input.Password
            }, cancellationToken);

            if (resultado.IsFailure)
            {
                // El email duplicado se marca en su campo; el resto arriba del formulario
                var campo = resultado.Error is ConflictError ? $"{nameof(Input)}.{nameof(Input.Email)}" : string.Empty;
                ModelState.AddModelError(campo, resultado.Error.Message);
                return Page();
            }

            // Cuenta creada: iniciamos sesión directamente
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                UsuarioClaims.CrearPrincipal(resultado.Value));

            // El recurso ya termina en coma ("...¡Bienvenido/a,"): solo añadimos espacio + nombre
            TempData["Exito"] = localizador["cuentaCreada"].Value + $" {resultado.Value.Nombre}!";
            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al registrar un usuario");
            ModelState.AddModelError(string.Empty, localizador["errorCrearCuenta"].Value);
            return Page();
        }
    }
}
public class RegistroInput()
{
    [Required(ErrorMessage = "nombreObligatorio")]
    [StringLength(100, ErrorMessage = "nombreMaximo100")]
    [Display(Name = "nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "apellidoObligatorio")]
    [StringLength(150, ErrorMessage = "apellidoMaximo150")]
    [Display(Name = "apellido")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "emailObligatorio")]
    [EmailAddress(ErrorMessage = "emailValido")]
    [StringLength(256, ErrorMessage = "emailMaximo256")]
    [Display(Name = "email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "contrasenaObligatoria")]
    [RegularExpression(UsuarioReglas.PasswordRegex, ErrorMessage = UsuarioReglas.PasswordMensaje)]
    [DataType(DataType.Password)]
    [Display(Name = "contrasena")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "repetirContrasena")]
    [Compare(nameof(Password), ErrorMessage = "contrasenasNoCoinciden")]
    [DataType(DataType.Password)]
    [Display(Name = "repetirContrasena")]
    public string ConfirmarPassword { get; set; } = string.Empty;
}
