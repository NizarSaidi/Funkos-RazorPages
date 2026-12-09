using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Funkos.Migrations
{
    /// <summary>
    /// Migración vacía a propósito.
    /// El snapshot (AppDbContextModelSnapshot) incluía las tablas de Identity (users, roles...),
    /// pero ninguna migración anterior llegó a crearlas y AppDbContext ya no las usa.
    /// Esta migración solo sirve para que el snapshot vuelva a coincidir con el modelo;
    /// no hay nada que borrar ni crear en la base de datos.
    /// </summary>
    public partial class QuitarIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
