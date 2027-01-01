using GestorSolicitudes.Infraestructura;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Pruebas.Integracion;

/// <summary>Crea una base temporal con las migraciones reales y la borra al terminar.</summary>
public sealed class BaseDePruebas : IAsyncLifetime
{
    private readonly DbContextOptions<GestorContexto> _opciones;

    public BaseDePruebas()
    {
        var conexion = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("GESTOR_SQL") ?? FabricaDeContexto.ConexionLocal)
        {
            // El nombre siempre es nuevo: las pruebas nunca usan ni borran una base existente.
            InitialCatalog = $"GestorSolicitudes_Pruebas_{Guid.NewGuid():N}"
        };
        Conexion = conexion.ConnectionString;
        _opciones = new DbContextOptionsBuilder<GestorContexto>().UseSqlServer(Conexion).Options;
    }

    public string Conexion { get; }

    public GestorContexto Abrir() => new(_opciones);

    public async Task InitializeAsync()
    {
        await using var contexto = Abrir();
        await contexto.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var contexto = Abrir();
        await contexto.Database.EnsureDeletedAsync();
    }
}

internal sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public DateTimeOffset Ahora { get; set; } = ahora;
    public override DateTimeOffset GetUtcNow() => Ahora;
}
