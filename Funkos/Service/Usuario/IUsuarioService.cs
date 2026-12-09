using CSharpFunctionalExtensions;
using Funkos.Dto.Usuario;
using Funkos.Errors;

namespace Funkos.Service.Usuario;

public interface IUsuarioService
{
    Task<Result<UsuarioDtoResponse, DomainErrors>> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Crea un usuario con el rol que indique el DTO (lo usa el seeder del administrador).</summary>
    Task<Result<UsuarioDtoResponse, DomainErrors>> CreateAsync(UsuarioCreateDto dto, CancellationToken cancellationToken = default);

    /// <summary>Registro público: crea la cuenta SIEMPRE con rol User, venga lo que venga en el DTO.</summary>
    Task<Result<UsuarioDtoResponse, DomainErrors>> RegistrarAsync(UsuarioCreateDto dto, CancellationToken cancellationToken = default);

    /// <summary>El propio usuario modifica sus datos (nunca su rol).</summary>
    Task<Result<UsuarioDtoResponse, DomainErrors>> ActualizarPerfilAsync(long id, UsuarioPerfilDto dto, CancellationToken cancellationToken = default);

    /// <summary>Comprueba email y contraseña contra la BD.</summary>
    Task<Result<UsuarioDtoResponse, DomainErrors>> ValidarCredencialesAsync(string email, string password, CancellationToken cancellationToken = default);
}
