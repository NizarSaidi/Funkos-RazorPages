using System.ComponentModel.DataAnnotations;
using Funkos.Models;

namespace Funkos.Dto.Usuario;

/// <summary>
/// Reglas comunes de validación de usuarios (para no repetir los textos).
/// </summary>
public static class UsuarioReglas
{
    /// <summary>Al menos una letra y un número, entre 8 y 100 caracteres.</summary>
    public const string PasswordRegex = @"^(?=.*[A-Za-zÁÉÍÓÚÜÑáéíóúüñ])(?=.*\d).{8,100}$";

    public const string PasswordMensaje = "La contraseña debe tener entre 8 y 100 caracteres e incluir al menos una letra y un número";
}

/// <summary>
/// Datos para crear un usuario: los usa el registro público (siempre con rol User)
/// y el seeder del administrador inicial (rol Admin).
/// </summary>
public record UsuarioCreateDto
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El nombre no puede superar los 100 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "El apellido no puede superar los 150 caracteres")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Debe ser un email válido")]
    [StringLength(256, ErrorMessage = "El email no puede superar los 256 caracteres")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [RegularExpression(UsuarioReglas.PasswordRegex, ErrorMessage = UsuarioReglas.PasswordMensaje)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio")]
    [EnumDataType(typeof(RolUsuario), ErrorMessage = "Rol no válido")]
    public RolUsuario Rol { get; set; } = RolUsuario.User;
}

/// <summary>
/// Datos que un usuario puede cambiar de SÍ MISMO desde "Mi zona".
/// No incluye el rol: nadie puede cambiarse su propio rol.
/// Si NuevaPassword viene vacía se conserva la contraseña actual.
/// </summary>
public record UsuarioPerfilDto
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El nombre no puede superar los 100 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "El apellido no puede superar los 150 caracteres")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Debe ser un email válido")]
    [StringLength(256, ErrorMessage = "El email no puede superar los 256 caracteres")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Obligatoria solo si se quiere cambiar la contraseña.</summary>
    public string? PasswordActual { get; set; }

    [RegularExpression(UsuarioReglas.PasswordRegex, ErrorMessage = UsuarioReglas.PasswordMensaje)]
    public string? NuevaPassword { get; set; }
}

/// <summary>
/// Datos de un usuario que se pueden mostrar. NO incluye la contraseña ni su hash.
/// </summary>
public record UsuarioDtoResponse(
    long Id,
    string Nombre,
    string Apellido,
    string Email,
    RolUsuario Rol
);
