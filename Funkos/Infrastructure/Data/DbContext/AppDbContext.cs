using Funkos.Models;
using Microsoft.EntityFrameworkCore;

namespace Funkos.Infrastructure.Data.DbContext;

public class AppDbContext(DbContextOptions<AppDbContext> options) : Microsoft.EntityFrameworkCore.DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Funko> Funkos => Set<Funko>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
       modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}