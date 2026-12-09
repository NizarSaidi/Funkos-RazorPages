using Funkos.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Funkos.DbContext.Configuration;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios", t =>
        {
            // Solo se admiten los valores del enum RolUsuario
            t.HasCheckConstraint("CK_Usuario_Rol", "\"Rol\" IN ('Admin', 'User')");
        });

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedOnAdd();

        builder.Property(u => u.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Apellido).HasMaxLength(150).IsRequired();

        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique(); // Email único

        // Hash de la contraseña
        builder.Property(u => u.Password).HasMaxLength(500).IsRequired();

        // El enum se guarda como texto legible ("Admin" / "User") en vez de 0 / 1
        builder.Property(u => u.Rol)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
    }
}
