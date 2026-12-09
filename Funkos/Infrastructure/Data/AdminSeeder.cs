using Funkos.Dto.Usuario;
using Funkos.Models;
using Funkos.Repositories.Usuario;
using Funkos.Service.Usuario;

namespace Funkos.Infrastructure.Data;

/// <summary>
/// Crea el administrador inicial si todavía no existe ningún usuario con rol Admin.
///
/// Las credenciales NO están en el código: se leen de la configuración, sección "AdminSeed"
/// (User Secrets en desarrollo o variables de entorno en cualquier entorno):
///   AdminSeed:Email      /  AdminSeed__Email
///   AdminSeed:Password   /  AdminSeed__Password
///   AdminSeed:Nombre     /  AdminSeed__Nombre    (opcional, "Administrador" por defecto)
///   AdminSeed:Apellido   /  AdminSeed__Apellido  (opcional, "Funkos" por defecto)
///
/// Es idempotente: si ya hay algún Admin no hace nada, así que nunca crea duplicados.
/// </summary>
public static class AdminSeeder
{
    public const string Seccion = "AdminSeed";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<UsuarioService>>();
        var repository = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var service = scope.ServiceProvider.GetRequiredService<IUsuarioService>();

        try
        {
            if (await repository.CountByRolAsync(RolUsuario.Admin) > 0)
            {
                logger.LogInformation("Seed de administrador: ya existe al menos un Admin, no se crea ninguno");
                return;
            }

            var seccion = configuration.GetSection(Seccion);
            var email = seccion["Email"];
            var password = seccion["Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "No existe ningún administrador y no hay credenciales en la configuración '{Seccion}'. " +
                    "Define AdminSeed:Email y AdminSeed:Password (User Secrets o variables de entorno AdminSeed__Email / AdminSeed__Password) y reinicia la web.",
                    Seccion);
                return;
            }

            // Si el email ya pertenece a un usuario normal, lo promovemos a Admin sin tocar su contraseña
            var existente = await repository.FindByEmailAsync(UsuarioService.NormalizarEmail(email));
            if (existente is not null)
            {
                await repository.UpdateAsync(existente.Id, existente with { Rol = RolUsuario.Admin });
                logger.LogInformation("Seed de administrador: el usuario {Id} ha pasado a ser Admin", existente.Id);
                return;
            }

            var resultado = await service.CreateAsync(new UsuarioCreateDto
            {
                Nombre = string.IsNullOrWhiteSpace(seccion["Nombre"]) ? "Administrador" : seccion["Nombre"]!,
                Apellido = string.IsNullOrWhiteSpace(seccion["Apellido"]) ? "Funkos" : seccion["Apellido"]!,
                Email = email,
                Password = password,
                Rol = RolUsuario.Admin
            });

            if (resultado.IsSuccess)
                logger.LogInformation("Seed de administrador: creado el administrador inicial (Id {Id})", resultado.Value.Id);
            else
                logger.LogError("Seed de administrador: no se pudo crear el administrador inicial: {Error}", resultado.Error.Message);
        }
        catch (Exception ex)
        {
            // No tumbamos la web por esto (p. ej. si aún no se ha aplicado la migración)
            logger.LogError(ex, "Seed de administrador: error al crear el administrador inicial (¿has ejecutado 'dotnet ef database update'?)");
        }
    }
}
