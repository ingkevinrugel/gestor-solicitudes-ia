using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestorSolicitudes.Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class Avisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AvisoPendiente",
                table: "Solicitudes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_AvisoPendiente",
                table: "Solicitudes",
                column: "Secuencia",
                filter: "[AvisoPendiente] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Solicitudes_AvisoPendiente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "AvisoPendiente",
                table: "Solicitudes");
        }
    }
}
