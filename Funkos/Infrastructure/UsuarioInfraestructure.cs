using Funkos.Repositories.Usuario;
using Funkos.Service.Usuario;
using Microsoft.AspNetCore.Identity;
using UsuarioModel = Funkos.Models.Usuario;

namespace Funkos.Infrastructure;

public static class UsuarioInfraestructure
{
    /// <summary>
    /// Registra el repositorio, el servicio y el hasher de contraseñas de usuarios.
    /// Necesita que AppDbContext ya esté registrado (lo hace Funkos.Web en su Program.cs).
    /// </summary>
    public static IServiceCollection AddUsuarioServices(this IServiceCollection services)
    {
        // PasswordHasher de ASP.NET Core: PBKDF2 con sal aleatoria por usuario
        services.AddSingleton<IPasswordHasher<UsuarioModel>, PasswordHasher<UsuarioModel>>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        return services;
    }
}
