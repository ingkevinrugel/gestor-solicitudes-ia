using System.Diagnostics;
using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace GestorSolicitudes.Pruebas.Integracion;

/// <summary>100.000 solicitudes, una por minuto desde el 1 de septiembre de 2026 en UTC.</summary>
public class VolumenPruebas(BaseDePruebas bd, ITestOutputHelper salida) : IClassFixture<BaseDePruebas>
{
    private const int Total = 100_000;
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    [Fact]
    public async Task Listado_e_informe_son_exactos_y_tardan_menos_de_un_segundo()
    {
        await using var contexto = bd.Abrir();
        contexto.Database.SetCommandTimeout(60);
        await contexto.Database.ExecuteSqlRawAsync($"""
            WITH n AS (SELECT TOP ({Total}) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS int) AS i
                       FROM sys.all_objects a CROSS JOIN sys.all_objects b)
            INSERT Solicitudes (Id, Canal, IdExterno, Contacto, Mensaje, RecibidaEn, Huella, Estado, Categoria, Urgencia)
            SELECT NEWID(), 'volumen', CAST(i AS varchar(10)), 'ana@ejemplo.test', REPLICATE(N'Mi pedido no ha llegado. ', 12),
                   DATEADD(minute, i, CAST('2026-09-01T00:00:00+00:00' AS datetimeoffset)), CONVERT(char(64), HASHBYTES('SHA2_256', CAST(i AS varchar(10))), 2),
                   CASE WHEN i % 10 = 0 THEN 'EnRevision' ELSE 'Cerrada' END, CASE i % 2 WHEN 0 THEN 'retraso' ELSE 'factura' END, 'media'
            FROM n ORDER BY i;
            INSERT CambiosClasificacion (SolicitudId, Persona, Fecha, CategoriaNueva, UrgenciaNueva)
            SELECT Id, 'Marta', RecibidaEn, 'retraso', 'media' FROM Solicitudes WHERE Secuencia % 20 = 1;
            INSERT MensajesCliente (SolicitudId, Tipo, Texto, Fecha, EnviadoEn)
            SELECT Id, CASE WHEN Secuencia % 2 = 0 THEN 'Automatica' WHEN Secuencia % 50 = 1 THEN 'Persona' ELSE 'Espera' END, 'Hola', RecibidaEn,
                   CASE WHEN Secuencia % 1000 = 0 THEN NULL ELSE RecibidaEn END FROM Solicitudes;
            """);

        var consultas = new Consultas(contexto);
        var primera = await Medir("primera página", () => consultas.ListarAsync(EstadoSolicitud.EnRevision, 0, 50));
        Assert.Equal(50, primera.Solicitudes.Count);
        var ultima = await Medir("última página", () => consultas.ListarAsync(EstadoSolicitud.EnRevision, Total - 100, 50));
        Assert.Equal(10, ultima.Solicitudes.Count);
        Assert.Null(ultima.Siguiente);

        var recientes = await Medir("últimas primero", () => consultas.ListarAsync(null, 0, 50, recientes: true));
        Assert.Equal(50, recientes.Solicitudes.Count);
        Assert.Equal(50, (await Medir("correos pendientes", () => consultas.RespuestasPendientesAsync(50))).Count);

        Assert.Equal(20, (await Medir("respuestas anteriores", () => consultas.RecientesAsync(default))).Count);

        // La semana del 19 de octubre termina con el cambio de hora: tiene 169 horas.
        var informe = await Medir("informe", () => consultas.InformeAsync(new DateOnly(2026, 10, 21), Madrid));
        Assert.Equal((new DateOnly(2026, 10, 19), new DateOnly(2026, 10, 25)), (informe.Desde, informe.Hasta));
        Assert.Equal(169 * 60, informe.Recibidas);
        Assert.All(informe.PorCategoria, c => Assert.Equal(169 * 30, c.Total));
        Assert.Equal(Total / 10, informe.Pendientes);
        Assert.Equal(169 * 60 / 20, informe.Corregidas);
        Assert.Equal([1440, 1440, 1440, 1440, 1440, 1440, 1500], informe.PorDia.Select(d => d.Total));
        Assert.Equal(169 * 60 * 9 / 10, informe.ResueltasPorIA);
        Assert.Equal(169 * 60 / 20, informe.DecididasPorPersonas);
        Assert.Equal(169 * 60 / 2, informe.ContestadasSolas);
    }

    private async Task<T> Medir<T>(string nombre, Func<Task<T>> accion)
    {
        var reloj = Stopwatch.StartNew();
        var resultado = await accion();
        salida.WriteLine($"{nombre}: {reloj.ElapsedMilliseconds} ms");
        Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(1), $"{nombre}: {reloj.Elapsed}");
        return resultado;
    }
}
