using Funkos.Dto.Usuario;
using Funkos.Models;
using Funkos.Repositories.Usuario;
using Funkos.Service.Usuario;

namespace Funkos.Infrastructure.Data;

public static class UsuarioSeeder
{
    private const string Seccion = "UsuarioSeed";

    private const string EmailPorDefecto = "usuario@funkos.com";
    private const string PasswordPorDefecto = "User1234";
    private const string NombrePorDefecto = "Usuario";
    private const string ApellidoPorDefecto = "Funkos";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<UsuarioService>>();
        var repository = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var service = scope.ServiceProvider.GetRequiredService<IUsuarioService>();

        try
        {
            var seccion = configuration.GetSection(Seccion);
            var email = string.IsNullOrWhiteSpace(seccion["Email"]) ? EmailPorDefecto : seccion["Email"]!.Trim();
            var password = string.IsNullOrWhiteSpace(seccion["Password"]) ? PasswordPorDefecto : seccion["Password"]!;
            var nombre = string.IsNullOrWhiteSpace(seccion["Nombre"]) ? NombrePorDefecto : seccion["Nombre"]!.Trim();
            var apellido = string.IsNullOrWhiteSpace(seccion["Apellido"]) ? ApellidoPorDefecto : seccion["Apellido"]!.Trim();

            var emailNormalizado = UsuarioService.NormalizarEmail(email);
            var existente = await repository.FindByEmailAsync(emailNormalizado);
            if (existente is not null)
            {
                logger.LogInformation("Seed de usuario: ya existe el usuario '{Email}' (Id {Id})", emailNormalizado, existente.Id);
                return;
            }

            var resultado = await service.CreateAsync(new UsuarioCreateDto
            {
                Nombre = nombre,
                Apellido = apellido,
                Email = emailNormalizado,
                Password = password,
                Rol = RolUsuario.User // Reemplaza por el valor real de tu enum RolUsuario
            });

            if (resultado.IsSuccess)
                logger.LogInformation("Seed de usuario: creado usuario '{Email}' (Id {Id})", emailNormalizado, resultado.Value.Id);
            else
                logger.LogWarning("Seed de usuario: fallo al crear '{Email}': {Error}", emailNormalizado, resultado.Error.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Seed de usuario: excepción inesperada al ejecutar el seed");
        }
    }
}