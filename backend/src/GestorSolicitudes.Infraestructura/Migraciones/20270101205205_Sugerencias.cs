using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestorSolicitudes.Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class Sugerencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Sugerencia",
                table: "Solicitudes",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MensajesCliente_Persona",
                table: "MensajesCliente",
                column: "Id",
                filter: "[Tipo] = 'Persona'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MensajesCliente_Persona",
                table: "MensajesCliente");

            migrationBuilder.DropColumn(
                name: "Sugerencia",
                table: "Solicitudes");
        }
    }
}
