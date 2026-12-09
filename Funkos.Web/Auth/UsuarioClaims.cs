using System.Security.Claims;
using Funkos.Dto.Usuario;
using Funkos.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Funkos.Web.Auth;

/// <summary>Nombres de las políticas de autorización de la web.</summary>
public static class Politicas
{
    /// <summary>Solo usuarios autenticados con rol Admin.</summary>
    public const string SoloAdmin = "SoloAdmin";

    /// <summary>Nombre del rol Admin tal y como va en la cookie y en [Authorize(Roles = ...)].</summary>
    public const string RolAdmin = nameof(RolUsuario.Admin);
}

/// <summary>
/// Construye la identidad que se guarda (cifrada) en la cookie de autenticación.
/// Solo lleva datos no sensibles: nunca la contraseña ni su hash.
/// </summary>
public static class UsuarioClaims
{
    public static ClaimsPrincipal CrearPrincipal(UsuarioDtoResponse usuario)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, $"{usuario.Nombre} {usuario.Apellido}"),
            new(ClaimTypes.GivenName, usuario.Nombre),
            new(ClaimTypes.Surname, usuario.Apellido),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Rol.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>Id del usuario de la cookie, o null si no hay sesión válida.</summary>
    public static long? ObtenerId(ClaimsPrincipal? user) =>
        long.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
