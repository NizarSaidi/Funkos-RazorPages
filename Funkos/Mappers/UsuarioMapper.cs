using Funkos.Dto.Usuario;
using UsuarioModel = Funkos.Models.Usuario;

namespace Funkos.Mappers;

public static class UsuarioMapper
{
    /// <summary>Convierte la entidad en un DTO sin la contraseña.</summary>
    public static UsuarioDtoResponse ToDtoResponse(UsuarioModel u) =>
        new(u.Id, u.Nombre, u.Apellido, u.Email, u.Rol);
}
