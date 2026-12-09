using System.Security.Claims;
using Funkos.Mappers;
using Funkos.Repositories.Usuario;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Abstractions;

namespace Funkos.Web.Auth;

/// <summary>
/// Revisa la cookie en cada petición contra la base de datos:
///  - si el usuario se ha eliminado, se cierra su sesión;
///  - si un administrador le ha cambiado el rol, el email o el nombre, la cookie se actualiza al momento.
/// Así un usuario degradado de Admin a User pierde el acceso enseguida, sin esperar a que caduque la cookie.
/// </summary>
public class UsuarioCookieEvents(IUsuarioRepository repository, ILogger<UsuarioCookieEvents> logger) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        // Solo se comprueba en peticiones a páginas (no en CSS, JS, imágenes...) para no consultar la BD de más
        if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<ActionDescriptor>() is null)
            return;

        var principal = context.Principal;
        var id = UsuarioClaims.ObtenerId(principal);

        var usuario = id is null
            ? null
            : await repository.FindByIdAsync(id.Value, context.HttpContext.RequestAborted);

        if (usuario is null)
        {
            logger.LogInformation("Sesión cerrada: el usuario {Id} ya no existe", id);
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        var cambiado =
            principal!.FindFirstValue(ClaimTypes.Role) != usuario.Rol.ToString() ||
            principal.FindFirstValue(ClaimTypes.Email) != usuario.Email ||
            principal.FindFirstValue(ClaimTypes.GivenName) != usuario.Nombre ||
            principal.FindFirstValue(ClaimTypes.Surname) != usuario.Apellido;

        if (cambiado)
        {
            context.ReplacePrincipal(UsuarioClaims.CrearPrincipal(UsuarioMapper.ToDtoResponse(usuario)));
            context.ShouldRenew = true; // reescribe la cookie con los datos nuevos
        }
    }
}
