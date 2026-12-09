using Funkos.Errors;

namespace Funkos.Sharedd.Error;

public class UsuarioError
{
    public static NotFoundError NotFound(long id) => NotFoundError.FromId(id, "Usuario");
    public static ValidationError BadRequest(string message) => ValidationError.Create(message);
    public static ConflictError EmailDuplicado(string email) => new($"Ya existe un usuario con el email '{email}'");

    /// <summary>Mensaje genérico: no revela si el email existe o no.</summary>
    public static ValidationError CredencialesIncorrectas() => ValidationError.Create("Email o contraseña incorrectos");

    public static ValidationError PasswordActualIncorrecta() =>
        ValidationError.Create("La contraseña actual no es correcta");
}
