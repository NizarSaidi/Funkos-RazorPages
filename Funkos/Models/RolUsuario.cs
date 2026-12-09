namespace Funkos.Models;

/// <summary>
/// Roles de la aplicación. Se guardan en la BD como texto ("Admin" / "User")
/// y su nombre es el que se usa en [Authorize(Roles = "...")].
/// </summary>
public enum RolUsuario
{
    Admin,
    User
}
