using System.ComponentModel.DataAnnotations;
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
/// Inicio de sesión con email y contraseña contra la tabla Usuarios.
/// Si las credenciales son correctas se emite la cookie de autenticación.
/// </summary>
[AllowAnonymous]
public class LogIn(IUsuarioService usuarioService, ILogger<LogIn> logger, IHtmlLocalizer<SharedResource> localizador) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>Página a la que volver tras el login (la pone el middleware al redirigir aquí).</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        // Si ya hay sesión, no tiene sentido volver a iniciarla
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var resultado = await usuarioService.ValidarCredencialesAsync(Input.Email, Input.Password, cancellationToken);
            if (resultado.IsFailure)
            {
                // Mensaje genérico: no se indica si falló el email o la contraseña
                ModelState.AddModelError(string.Empty, resultado.Error.Message);
                return Page();
            }

            var principal = UsuarioClaims.CrearPrincipal(resultado.Value);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = Input.RememberMe, // "Recordarme": la cookie sobrevive al cerrar el navegador
                    AllowRefresh = true
                });

            // Espacio entre el saludo ("Bienvenido/a,") y el nombre
            TempData["Exito"] = localizador["bienvenido"].Value + $" {resultado.Value.Nombre}";

            // Solo se redirige a URLs locales (evita redirecciones abiertas a otros dominios)
            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                return LocalRedirect(ReturnUrl);

            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al iniciar sesión");
            ModelState.AddModelError(string.Empty, localizador["errorInicioSesion"].Value);
            return Page();
        }
    }
}

public class LoginInput()
{
    [Required(ErrorMessage = "emailObligatorio")]
    [EmailAddress(ErrorMessage = "emailValido")]
    [Display(Name = "email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "contrasenaObligatoria")]
    [DataType(DataType.Password)]
    [Display(Name = "contrasena")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "recordarme")]
    public bool RememberMe { get; set; }
}
