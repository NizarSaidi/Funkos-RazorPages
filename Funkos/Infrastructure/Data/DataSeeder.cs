using Funkos.DbContext;
using Funkos.Infrastructure.Data.DbContext;
using Funkos.Models;
using Funkos.Mongo;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace Funkos.Infrastructure.Data;

/// <summary>
/// Datos semilla para desarrollo: proveedores (MongoDB), categorías y Funkos (PostgreSQL).
/// Los ids NO se escriben a mano: los de categoría los genera el YouTubeIdValueGenerator de EF Core
/// y los de proveedor los genera MongoDB al insertar.
/// Solo inserta si la tabla/colección está vacía, así que se puede ejecutar en cada arranque
/// sin duplicar datos.
/// </summary>
public static class DataSeeder
{
    // Carpeta pública de las imágenes (wwwroot/uploads/funkos).
    // Cada Funko tiene SU PROPIO archivo: si dos compartieran imagen, al editar o borrar uno
    // FunkoService borraría el archivo del disco y el otro se quedaría sin imagen.
    private const string Carpeta = "/uploads/funkos/";

    /// <summary>
    /// Inserta los datos semilla. Se llama desde Program.cs solo en Development.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        // El DbContext es Scoped: hay que crear un scope para pedirlo fuera de una petición HTTP
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        // 1. Proveedores primero: los Funkos necesitan sus ids (generados por MongoDB)
        List<string> proveedorIds;
        try
        {
            proveedorIds = await SeedProveedoresAsync(scope.ServiceProvider.GetRequiredService<MongoDbContext>(), logger);
        }
        catch (Exception ex)
        {
            // Sin proveedores no podemos crear Funkos (ProveedorId es obligatorio)
            logger.LogError(ex, "No se pudieron insertar los proveedores semilla en MongoDB; no se insertan Funkos");
            return;
        }

        // 2. Categorías y Funkos en PostgreSQL
        try
        {
            await SeedPostgresAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), proveedorIds, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudieron insertar los datos semilla en PostgreSQL (¿BD sin migrar?)");
        }
    }

    /// <summary>
    /// Inserta 2 proveedores si la colección está vacía y devuelve los ids de los proveedores que hay.
    /// </summary>
    private static async Task<List<string>> SeedProveedoresAsync(MongoDbContext mongo, ILogger logger)
    {
        if (await mongo.Proveedores.CountDocumentsAsync(FilterDefinition<Proveedor>.Empty) == 0)
        {
            var ahora = DateTime.UtcNow;
            // Sin Id: al insertar, el driver de MongoDB genera un ObjectId nuevo para cada uno
            await mongo.Proveedores.InsertManyAsync(
            [
                new Proveedor { Name = "Funko Inc.", Descripcion = "Fabricante oficial de Funko Pop", CreateAt = ahora },
                new Proveedor { Name = "Hot Topic", Descripcion = "Distribuidor de ediciones exclusivas", CreateAt = ahora }
            ]);
            logger.LogInformation("Datos semilla: proveedores insertados en MongoDB");
        }

        // Leemos los ids reales (recién generados o los que ya hubiera)
        var proveedores = await mongo.Proveedores.Find(FilterDefinition<Proveedor>.Empty).ToListAsync();
        return proveedores.Select(p => p.Id.ToString()).ToList();
    }

    private static async Task SeedPostgresAsync(AppDbContext db, List<string> proveedorIds, ILogger logger)
    {
        // IgnoreQueryFilters: cuenta también los Funkos borrados lógicamente
        if (await db.Categorias.AnyAsync() || await db.Funkos.IgnoreQueryFilters().AnyAsync())
            return;

        // Npgsql exige fechas en UTC para columnas "timestamp with time zone"
        var ahora = DateTime.UtcNow;

        // Sin IdY: al hacer Add, EF Core llama al YouTubeIdValueGenerator y rellena IdY
        var marvel = new Categoria { Name = "Marvel", Descripcion = "Superhéroes del universo Marvel", CreateAt = ahora };
        var disney = new Categoria { Name = "Disney", Descripcion = "Personajes clásicos de Disney y Pixar", CreateAt = ahora };
        var anime = new Categoria { Name = "Anime", Descripcion = "Series y películas de animación japonesa", CreateAt = ahora };
        var gaming = new Categoria { Name = "Gaming", Descripcion = "Personajes de videojuegos", CreateAt = ahora };
        var futbol = new Categoria { Name = "Fútbol", Descripcion = "Figuras de futbolistas", CreateAt = ahora };
        db.Categorias.AddRange(marvel, disney, anime, gaming, futbol);

        // A partir de aquí marvel.IdY, disney.IdY... ya tienen su id generado
        var prov1 = proveedorIds[0];
        var prov2 = proveedorIds.Count > 1 ? proveedorIds[1] : proveedorIds[0];

        // Un Funko por cada imagen de wwwroot/uploads/funkos (seed_*): ninguno comparte archivo
        db.Funkos.AddRange(
            NuevoFunko("Iron Man", 14.99m, 25, marvel.IdY, prov1, "seed_iron-man.svg", ahora),
            NuevoFunko("Spider-Man", 12.99m, 40, marvel.IdY, prov1, "seed_spider-man.svg", ahora),
            NuevoFunko("Thor", 13.50m, 15, marvel.IdY, prov2, "seed_thor.svg", ahora),
            NuevoFunko("Mickey Mouse", 11.99m, 30, disney.IdY, prov1, "seed_mickey-mouse.svg", ahora),
            NuevoFunko("Stitch", 15.99m, 20, disney.IdY, prov2, "seed_stitch.svg", ahora),
            NuevoFunko("Buzz Lightyear", 12.50m, 18, disney.IdY, prov1, "seed_buzz-lightyear.svg", ahora),
            NuevoFunko("Goku", 16.99m, 22, anime.IdY, prov1, "seed_goku.svg", ahora),
            NuevoFunko("Naruto", 14.50m, 12, anime.IdY, prov2, "seed_naruto.svg", ahora),
            NuevoFunko("Pikachu", 13.99m, 50, gaming.IdY, prov1, "seed_pikachu.svg", ahora),
            NuevoFunko("Master Chief", 17.99m, 8, gaming.IdY, prov2, "seed_master-chief.svg", ahora),
            NuevoFunko("Puyol", 19.99m, 10, futbol.IdY, prov2, "seed_puyol.png", ahora),
            NuevoFunko("Messi", 21.99m, 35, futbol.IdY, prov1, "seed_messi.png", ahora)
        );

        await db.SaveChangesAsync();
        logger.LogInformation("Datos semilla: categorías y Funkos insertados en PostgreSQL");
    }

    private static Funko NuevoFunko(string name, decimal precio, int stock, string categoriaId, string proveedorId, string archivoImagen, DateTime ahora) =>
        new()
        {
            Name = name,
            Precio = precio,
            Stock = stock,
            CategoriaId = categoriaId,
            ProveedorId = proveedorId,
            Imagen = Carpeta + archivoImagen,
            CreateAt = ahora
        };
}
