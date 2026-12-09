using System.ComponentModel.DataAnnotations;

namespace Funkos.Models;

/// <summary>
/// Usuario de la aplicación web (login con cookies).
/// La propiedad Password guarda SIEMPRE el hash de la contraseña (PasswordHasher de ASP.NET Core),
/// nunca la contraseña en texto plano.
/// </summary>
public record Usuario
{
    public long Id { get; init; }

    [Required, StringLength(100)]
    public required string Nombre { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public required string Apellido { get; set; } = string.Empty;

    /// <summary>Email único. Se guarda normalizado (sin espacios y en minúsculas).</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; set; } = string.Empty;

    /// <summary>Hash de la contraseña (PBKDF2 del PasswordHasher). Nunca se muestra en las vistas.</summary>
    [Required, StringLength(500)]
    public required string Password { get; set; } = string.Empty;

    [Required]
    public RolUsuario Rol { get; set; } = RolUsuario.User;
}
