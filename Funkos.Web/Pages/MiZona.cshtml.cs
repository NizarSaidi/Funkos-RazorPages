using System.ComponentModel.DataAnnotations;
using Funkos.Dto.Usuario;
using Funkos.Errors;
using Funkos.Models;
using Funkos.Service.Usuario;
using Funkos.Sharedd.Error;
using Funkos.Web.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Zona privada: cualquier usuario autenticado (Admin o User) ve y modifica SUS PROPIOS datos.
/// El Id sale siempre de la cookie, nunca del formulario: no se pueden editar datos de otro usuario.
/// El rol se muestra pero no se puede cambiar.
/// </summary>
[Authorize]
public class MiZona(IUsuarioService usuarioService, ILogger<MiZona> logger) : PageModel
{
    [BindProperty]
    public PerfilInput Input { get; set; } = new();

    /// <summary>Rol actual (solo para mostrarlo).</summary>
    public RolUsuario Rol { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var id = UsuarioClaims.ObtenerId(User);
        if (id is null) return Challenge();

        var resultado = await usuarioService.GetByIdAsync(id.Value, cancellationToken);
        if (resultado.IsFailure) return Challenge();

        var u = resultado.Value;
        Rol = u.Rol;
        Input = new PerfilInput { Nombre = u.Nombre, Apellido = u.Apellido, Email = u.Email };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var id = UsuarioClaims.ObtenerId(User);
        if (id is null) return Challenge();

        if (!ModelState.IsValid)
        {
            await CargarRolAsync(id.Value, cancellationToken);
            return Page();
        }

        try
        {
            var resultado = await usuarioService.ActualizarPerfilAsync(id.Value, new UsuarioPerfilDto
            {
                Nombre = Input.Nombre,
                Apellido = Input.Apellido,
                Email = Input.Email,
                PasswordActual = Input.PasswordActual,
                NuevaPassword = string.IsNullOrWhiteSpace(Input.NuevaPassword) ? null : Input.NuevaPassword
            }, cancellationToken);

            if (resultado.IsFailure)
            {
                var campo = resultado.Error switch
                {
                    ConflictError => $"{nameof(Input)}.{nameof(Input.Email)}",
                    ValidationError when resultado.Error.Message == UsuarioError.PasswordActualIncorrecta().Message
                        => $"{nameof(Input)}.{nameof(Input.PasswordActual)}",
                    _ => string.Empty
                };
                ModelState.AddModelError(campo, resultado.Error.Message);
                await CargarRolAsync(id.Value, cancellationToken);
                return Page();
            }

            // Renovamos la cookie para que el menú muestre ya el nombre / email nuevos
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                UsuarioClaims.CrearPrincipal(resultado.Value));

            TempData["Exito"] = string.IsNullOrWhiteSpace(Input.NuevaPassword)
                ? "Tus datos se han actualizado correctamente"
                : "Tus datos y tu contraseña se han actualizado correctamente";

            return RedirectToPage(); // Post-Redirect-Get
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al actualizar el perfil del usuario {Id}", id);
            ModelState.AddModelError(string.Empty, "No se han podido guardar los cambios. Inténtalo de nuevo más tarde.");
            await CargarRolAsync(id.Value, cancellationToken);
            return Page();
        }
    }

    private async Task CargarRolAsync(long id, CancellationToken cancellationToken)
    {
        var resultado = await usuarioService.GetByIdAsync(id, cancellationToken);
        if (resultado.IsSuccess) Rol = resultado.Value.Rol;
    }

    /// <summary>Campos editables. No hay Id ni Rol: no se pueden "colar" en el POST.</summary>
    public class PerfilInput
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

        /// <summary>Solo hace falta para cambiar la contraseña.</summary>
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña actual")]
        public string? PasswordActual { get; set; }

        [RegularExpression(UsuarioReglas.PasswordRegex, ErrorMessage = UsuarioReglas.PasswordMensaje)]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string? NuevaPassword { get; set; }

        [Compare(nameof(NuevaPassword), ErrorMessage = "Las contraseñas no coinciden")]
        [DataType(DataType.Password)]
        [Display(Name = "Repetir nueva contraseña")]
        public string? ConfirmarPassword { get; set; }
    }
}
