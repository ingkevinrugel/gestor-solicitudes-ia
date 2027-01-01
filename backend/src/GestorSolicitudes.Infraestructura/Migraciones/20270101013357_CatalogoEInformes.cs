using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestorSolicitudes.Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class CatalogoEInformes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Solicitudes_Estado_RecibidaEn",
                table: "Solicitudes");

            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Responsable = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ExigeRevision = table.Column<bool>(type: "bit", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Codigo);
                });

            migrationBuilder.CreateTable(
                name: "ExpresionesRevision",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Texto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpresionesRevision", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Urgencias",
                columns: table => new
                {
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urgencias", x => x.Codigo);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Estado_Secuencia",
                table: "Solicitudes",
                columns: new[] { "Estado", "Secuencia" });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_RecibidaEn",
                table: "Solicitudes",
                column: "RecibidaEn")
                .Annotation("SqlServer:Include", new[] { "Categoria" });

            migrationBuilder.CreateIndex(
                name: "IX_CambiosClasificacion_Fecha",
                table: "CambiosClasificacion",
                column: "Fecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "ExpresionesRevision");

            migrationBuilder.DropTable(
                name: "Urgencias");

            migrationBuilder.DropIndex(
                name: "IX_Solicitudes_Estado_Secuencia",
                table: "Solicitudes");

            migrationBuilder.DropIndex(
                name: "IX_Solicitudes_RecibidaEn",
                table: "Solicitudes");

            migrationBuilder.DropIndex(
                name: "IX_CambiosClasificacion_Fecha",
                table: "CambiosClasificacion");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Estado_RecibidaEn",
                table: "Solicitudes",
                columns: new[] { "Estado", "RecibidaEn" });
        }
    }
}
