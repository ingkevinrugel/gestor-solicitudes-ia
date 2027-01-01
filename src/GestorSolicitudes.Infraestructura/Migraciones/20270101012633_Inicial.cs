using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestorSolicitudes.Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Solicitudes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Canal = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    IdExterno = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Contacto = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecibidaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Huella = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    PosibleDuplicadoDe = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Urgencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MotivoRevision = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Responsable = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Secuencia = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Solicitudes", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                });

            migrationBuilder.CreateTable(
                name: "CambiosClasificacion",
                columns: table => new
                {
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Persona = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CategoriaAnterior = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UrgenciaAnterior = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CategoriaNueva = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UrgenciaNueva = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CambiosClasificacion", x => new { x.SolicitudId, x.Id });
                    table.ForeignKey(
                        name: "FK_CambiosClasificacion_Solicitudes_SolicitudId",
                        column: x => x.SolicitudId,
                        principalTable: "Solicitudes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntentosClasificacion",
                columns: table => new
                {
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Modelo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VersionInstrucciones = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Inicio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DuracionMs = table.Column<long>(type: "bigint", nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentosClasificacion", x => new { x.SolicitudId, x.Id });
                    table.ForeignKey(
                        name: "FK_IntentosClasificacion_Solicitudes_SolicitudId",
                        column: x => x.SolicitudId,
                        principalTable: "Solicitudes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Canal_IdExterno",
                table: "Solicitudes",
                columns: new[] { "Canal", "IdExterno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Estado_RecibidaEn",
                table: "Solicitudes",
                columns: new[] { "Estado", "RecibidaEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Huella_RecibidaEn",
                table: "Solicitudes",
                columns: new[] { "Huella", "RecibidaEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_Secuencia",
                table: "Solicitudes",
                column: "Secuencia",
                unique: true)
                .Annotation("SqlServer:Clustered", true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CambiosClasificacion");

            migrationBuilder.DropTable(
                name: "IntentosClasificacion");

            migrationBuilder.DropTable(
                name: "Solicitudes");
        }
    }
}
