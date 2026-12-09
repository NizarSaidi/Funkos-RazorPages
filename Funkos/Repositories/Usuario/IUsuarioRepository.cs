using Funkos.Models;
using UsuarioModel = Funkos.Models.Usuario;

namespace Funkos.Repositories.Usuario;

public interface IUsuarioRepository
{
    Task<UsuarioModel?> FindByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<UsuarioModel?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<UsuarioModel> CreateAsync(UsuarioModel nuevo, CancellationToken cancellationToken = default);
    Task<UsuarioModel?> UpdateAsync(long id, UsuarioModel actualizado, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, long? excluirId = null, CancellationToken cancellationToken = default);
    Task<int> CountByRolAsync(RolUsuario rol, CancellationToken cancellationToken = default);
}
