using System.ComponentModel.DataAnnotations;
using Funkos.Dto.Usuario;
using Funkos.Errors;
using Funkos.Service.Usuario;
using Funkos.Web.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Registro público: cualquiera sin sesión puede crearse una cuenta.
/// La cuenta se crea SIEMPRE con rol User y, al terminar, se inicia sesión automáticamente.
/// </summary>
[AllowAnonymous]
public class Registrarse(IUsuarioService usuarioService, ILogger<Registrarse> logger) : PageModel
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

            TempData["Exito"] = $"Cuenta creada. ¡Bienvenido/a, {resultado.Value.Nombre}!";
            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al registrar un usuario");
            ModelState.AddModelError(string.Empty, "No se ha podido crear la cuenta. Inténtalo de nuevo más tarde.");
            return Page();
        }
    }

    public class RegistroInput
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio")]
        [StringLength(150, ErrorMessage = "El apellido no puede superar los 150 caracteres")]
        [Display(Name = "Apellido")]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "El email es obligatorio")]
        [EmailAddress(ErrorMessage = "Debe ser un email válido")]
        [StringLength(256, ErrorMessage = "El email no puede superar los 256 caracteres")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [RegularExpression(UsuarioReglas.PasswordRegex, ErrorMessage = UsuarioReglas.PasswordMensaje)]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Repite la contraseña")]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden")]
        [DataType(DataType.Password)]
        [Display(Name = "Repetir contraseña")]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}
