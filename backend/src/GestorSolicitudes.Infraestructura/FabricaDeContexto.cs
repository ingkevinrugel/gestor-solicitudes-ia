using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestorSolicitudes.Infraestructura;

/// <summary>Solo la usa <c>dotnet ef</c> para crear y aplicar migraciones.</summary>
public sealed class FabricaDeContexto : IDesignTimeDbContextFactory<GestorContexto>
{
    public const string ConexionLocal =
        @"Server=localhost\SQLEXPRESS;Database=GestorSolicitudes;Integrated Security=True;TrustServerCertificate=True";

    public GestorContexto CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<GestorContexto>()
            .UseSqlServer(Environment.GetEnvironmentVariable("GESTOR_SQL") ?? ConexionLocal)
            .Options);
}
