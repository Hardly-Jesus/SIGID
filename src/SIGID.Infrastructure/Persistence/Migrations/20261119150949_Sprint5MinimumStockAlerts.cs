using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIGID.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Sprint 5 (HU-22): indica si el nivel mínimo de cada producto se configuró expresamente.
    /// Solo agrega una columna; no modifica existencias, movimientos ni ventas.
    /// </summary>
    public partial class Sprint5MinimumStockAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMinimumStockConfigured",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Productos existentes: un mínimo mayor que cero se registró expresamente en el formulario.
            // Los que tienen 0 quedan "pendientes de configurar" hasta que el administrador lo confirme.
            // EXEC compila la instrucción al ejecutarla, así también funciona en un script único de SSMS.
            migrationBuilder.Sql("EXEC(N'UPDATE [Products] SET [IsMinimumStockConfigured] = 1 WHERE [MinimumStock] > 0');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMinimumStockConfigured",
                table: "Products");
        }
    }
}
