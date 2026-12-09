using Funkos.Dto.Usuario;
using Funkos.Models;
using Funkos.Repositories.Usuario;
using Funkos.Service.Usuario;

namespace Funkos.Infrastructure.Data;

/// <summary>
/// Crea el administrador inicial (dato semilla) si todavía no existe ningún usuario con rol Admin.
///
/// Credenciales por defecto (constantes de esta clase):
///   Email: admin@funkos.com   Contraseña: Admin1234
///
/// Opcionalmente se pueden sobrescribir con la sección "AdminSeed" de la configuración
/// (AdminSeed:Email, AdminSeed:Password, AdminSeed:Nombre, AdminSeed:Apellido).
///
/// Es idempotente: si ya hay algún Admin no hace nada, así que nunca crea duplicados.
/// </summary>
public static class AdminSeeder
{
    private const string Seccion = "AdminSeed";

    // Datos semilla del administrador inicial
    private const string EmailPorDefecto = "admin@funkos.com";
    private const string PasswordPorDefecto = "Admin1234";
    private const string NombrePorDefecto = "Administrador";
    private const string ApellidoPorDefecto = "Funkos";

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
            // Si no hay configuración, se usan los datos semilla de esta clase
            var email = string.IsNullOrWhiteSpace(seccion["Email"]) ? EmailPorDefecto : seccion["Email"]!;
            var password = string.IsNullOrWhiteSpace(seccion["Password"]) ? PasswordPorDefecto : seccion["Password"]!;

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
                Nombre = string.IsNullOrWhiteSpace(seccion["Nombre"]) ? NombrePorDefecto : seccion["Nombre"]!,
                Apellido = string.IsNullOrWhiteSpace(seccion["Apellido"]) ? ApellidoPorDefecto : seccion["Apellido"]!,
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
