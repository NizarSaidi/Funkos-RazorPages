using System.ComponentModel.DataAnnotations;
using CSharpFunctionalExtensions;
using Funkos.Dto.Usuario;
using Funkos.Errors;
using Funkos.Mappers;
using Funkos.Models;
using Funkos.Repositories.Usuario;
using Funkos.Sharedd.Error;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UsuarioModel = Funkos.Models.Usuario;

namespace Funkos.Service.Usuario;

/// <summary>
/// Lógica de negocio de usuarios: registro, edición del propio perfil, login,
/// hashing de contraseñas y email único.
/// </summary>
public class UsuarioService(
    IUsuarioRepository repository,
    IPasswordHasher<UsuarioModel> passwordHasher,
    ILogger<UsuarioService> logger) : IUsuarioService
{
    // Hash "de relleno": si el email no existe también verificamos un hash, así la respuesta
    // tarda lo mismo y no se puede averiguar qué emails están registrados midiendo el tiempo.
    private static readonly Lazy<string> HashFicticio = new(() =>
        new PasswordHasher<UsuarioModel>().HashPassword(null!, Guid.NewGuid().ToString()));

    /// <summary>Email normalizado: sin espacios y en minúsculas (así el índice único no distingue mayúsculas).</summary>
    public static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<Result<UsuarioDtoResponse, DomainErrors>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var usuario = await repository.FindByIdAsync(id, cancellationToken);
        return usuario is null
            ? Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.NotFound(id))
            : Result.Success<UsuarioDtoResponse, DomainErrors>(UsuarioMapper.ToDtoResponse(usuario));
    }

    public Task<Result<UsuarioDtoResponse, DomainErrors>> RegistrarAsync(UsuarioCreateDto dto, CancellationToken cancellationToken = default)
    {
        // Desde el registro público nadie puede darse de alta como Admin
        return CreateAsync(dto with { Rol = RolUsuario.User }, cancellationToken);
    }

    public async Task<Result<UsuarioDtoResponse, DomainErrors>> CreateAsync(UsuarioCreateDto dto, CancellationToken cancellationToken = default)
    {
        // Validamos también aquí (Data Annotations) para no depender solo de la página
        var errores = Validar(dto);
        if (errores is not null) return Result.Failure<UsuarioDtoResponse, DomainErrors>(errores);

        var email = NormalizarEmail(dto.Email);
        if (await repository.ExistsByEmailAsync(email, null, cancellationToken))
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.EmailDuplicado(email));

        var usuario = new UsuarioModel
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            Email = email,
            Password = string.Empty,
            Rol = dto.Rol
        };
        usuario.Password = passwordHasher.HashPassword(usuario, dto.Password);

        try
        {
            var creado = await repository.CreateAsync(usuario, cancellationToken);
            logger.LogInformation("Usuario {Id} creado con rol {Rol}", creado.Id, creado.Rol);
            return Result.Success<UsuarioDtoResponse, DomainErrors>(UsuarioMapper.ToDtoResponse(creado));
        }
        catch (DbUpdateException ex) when (EsEmailDuplicado(ex))
        {
            // Dos registros simultáneos con el mismo email: la BD lo frena con el índice único
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.EmailDuplicado(email));
        }
    }

    public async Task<Result<UsuarioDtoResponse, DomainErrors>> ActualizarPerfilAsync(long id, UsuarioPerfilDto dto, CancellationToken cancellationToken = default)
    {
        var errores = Validar(dto);
        if (errores is not null) return Result.Failure<UsuarioDtoResponse, DomainErrors>(errores);

        var actual = await repository.FindByIdAsync(id, cancellationToken);
        if (actual is null) return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.NotFound(id));

        var email = NormalizarEmail(dto.Email);
        if (await repository.ExistsByEmailAsync(email, id, cancellationToken))
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.EmailDuplicado(email));

        // El rol NO se toca: se conserva el que ya tenía
        var cambios = actual with
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            Email = email
        };

        // Cambio de contraseña: hay que demostrar que se conoce la actual
        if (!string.IsNullOrWhiteSpace(dto.NuevaPassword))
        {
            var verificacion = string.IsNullOrEmpty(dto.PasswordActual)
                ? PasswordVerificationResult.Failed
                : passwordHasher.VerifyHashedPassword(actual, actual.Password, dto.PasswordActual);

            if (verificacion == PasswordVerificationResult.Failed)
                return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.PasswordActualIncorrecta());

            cambios.Password = passwordHasher.HashPassword(cambios, dto.NuevaPassword);
        }

        try
        {
            var actualizado = await repository.UpdateAsync(id, cambios, cancellationToken);
            if (actualizado is null) return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.NotFound(id));

            logger.LogInformation("El usuario {Id} ha actualizado su perfil", id);
            return Result.Success<UsuarioDtoResponse, DomainErrors>(UsuarioMapper.ToDtoResponse(actualizado));
        }
        catch (DbUpdateException ex) when (EsEmailDuplicado(ex))
        {
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.EmailDuplicado(email));
        }
    }

    public async Task<Result<UsuarioDtoResponse, DomainErrors>> ValidarCredencialesAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.CredencialesIncorrectas());

        var usuario = await repository.FindByEmailAsync(NormalizarEmail(email), cancellationToken);
        if (usuario is null)
        {
            passwordHasher.VerifyHashedPassword(null!, HashFicticio.Value, password);
            logger.LogWarning("Intento de login fallido (email no registrado)");
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.CredencialesIncorrectas());
        }

        var resultado = passwordHasher.VerifyHashedPassword(usuario, usuario.Password, password);
        if (resultado == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Intento de login fallido para el usuario {Id}", usuario.Id);
            return Result.Failure<UsuarioDtoResponse, DomainErrors>(UsuarioError.CredencialesIncorrectas());
        }

        // Si el hash se creó con parámetros antiguos, lo regeneramos con los actuales
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var rehash = usuario with { Password = passwordHasher.HashPassword(usuario, password) };
            await repository.UpdateAsync(usuario.Id, rehash, cancellationToken);
        }

        logger.LogInformation("Login correcto del usuario {Id}", usuario.Id);
        return Result.Success<UsuarioDtoResponse, DomainErrors>(UsuarioMapper.ToDtoResponse(usuario));
    }

    /// <summary>Valida las Data Annotations del DTO y devuelve un ValidationError con todos los mensajes.</summary>
    private static ValidationError? Validar(object dto)
    {
        var resultados = new List<ValidationResult>();
        if (Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true))
            return null;

        return UsuarioError.BadRequest(string.Join("; ", resultados.Select(r => r.ErrorMessage)));
    }

    /// <summary>23505 = unique_violation en PostgreSQL.</summary>
    private static bool EsEmailDuplicado(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: "23505" };
}
