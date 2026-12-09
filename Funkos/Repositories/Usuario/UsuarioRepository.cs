using Funkos.Infrastructure.Data.DbContext;
using Funkos.Models;
using Microsoft.EntityFrameworkCore;
using UsuarioModel = Funkos.Models.Usuario;

namespace Funkos.Repositories.Usuario;

/// <summary>
/// Acceso a la tabla Usuarios con el mismo AppDbContext (PostgreSQL) que el resto del proyecto.
/// Los emails llegan ya normalizados desde el servicio (trim + minúsculas).
/// </summary>
public class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public async Task<UsuarioModel?> FindByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<UsuarioModel?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public async Task<UsuarioModel> CreateAsync(UsuarioModel nuevo, CancellationToken cancellationToken = default)
    {
        // Entidad nueva con solo los campos permitidos (el Id lo genera la BD)
        var usuario = new UsuarioModel
        {
            Nombre = nuevo.Nombre,
            Apellido = nuevo.Apellido,
            Email = nuevo.Email,
            Password = nuevo.Password,
            Rol = nuevo.Rol
        };
        await db.Usuarios.AddAsync(usuario, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return usuario;
    }

    public async Task<UsuarioModel?> UpdateAsync(long id, UsuarioModel actualizado, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (usuario is null) return null;

        usuario.Nombre = actualizado.Nombre;
        usuario.Apellido = actualizado.Apellido;
        usuario.Email = actualizado.Email;
        usuario.Password = actualizado.Password; // el servicio decide si es el hash nuevo o el actual
        usuario.Rol = actualizado.Rol;

        await db.SaveChangesAsync(cancellationToken);
        return usuario;
    }

    public async Task<bool> ExistsByEmailAsync(string email, long? excluirId = null, CancellationToken cancellationToken = default)
    {
        return await db.Usuarios.AnyAsync(u => u.Email == email && (excluirId == null || u.Id != excluirId), cancellationToken);
    }

    public async Task<int> CountByRolAsync(RolUsuario rol, CancellationToken cancellationToken = default)
    {
        return await db.Usuarios.CountAsync(u => u.Rol == rol, cancellationToken);
    }
}
