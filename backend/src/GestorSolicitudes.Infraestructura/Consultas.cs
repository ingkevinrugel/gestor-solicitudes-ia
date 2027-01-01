using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Infraestructura;

public sealed record ResumenSolicitud(
    Guid Id, string Canal, string Contacto, string Extracto, DateTimeOffset RecibidaEn, EstadoSolicitud Estado,
    string? Categoria, string? Urgencia, MotivoRevision? MotivoRevision, string? Responsable, Guid? PosibleDuplicadoDe);

/// <param name="Siguiente">Valor para pedir la página siguiente, o nulo si no hay más.</param>
public sealed record Pagina(IReadOnlyList<ResumenSolicitud> Solicitudes, long? Siguiente);

public sealed record TotalPorCategoria(string? Categoria, int Total);

/// <param name="Pendientes">Solicitudes sin cerrar ahora mismo, de cualquier semana.</param>
/// <param name="Corregidas">Solicitudes que una persona corrigió durante la semana.</param>
public sealed record InformeSemanal(
    DateOnly Desde, DateOnly Hasta, int Recibidas, IReadOnlyList<TotalPorCategoria> PorCategoria, int Pendientes, int Corregidas);

/// <summary>Lecturas que SQL Server resuelve sin cargar las solicitudes completas en memoria.</summary>
public sealed class Consultas(GestorContexto contexto)
{
    public const int LimiteMaximo = 200;
    private const int LongitudExtracto = 200;

    /// <summary>De la más antigua a la más reciente. El cursor evita recorrer las páginas anteriores.</summary>
    public async Task<Pagina> ListarAsync(EstadoSolicitud? estado, long despuesDe, int limite, CancellationToken cancelacion = default)
    {
        limite = Math.Clamp(limite, 1, LimiteMaximo);
        var consulta = contexto.Solicitudes.AsNoTracking().Where(s => EF.Property<long>(s, "Secuencia") > despuesDe);
        if (estado is not null)
            consulta = consulta.Where(s => s.Estado == estado);

        var filas = await consulta
            .OrderBy(s => EF.Property<long>(s, "Secuencia"))
            .Take(limite + 1)
            .Select(s => new
            {
                Secuencia = EF.Property<long>(s, "Secuencia"),
                Resumen = new ResumenSolicitud(
                    s.Id, s.Canal, s.Contacto, s.Mensaje.Substring(0, LongitudExtracto), s.RecibidaEn, s.Estado,
                    s.Categoria, s.Urgencia, s.MotivoRevision, s.Responsable, s.PosibleDuplicadoDe)
            })
            .ToListAsync(cancelacion);

        var hayMas = filas.Count > limite;
        return new Pagina([.. filas.Take(limite).Select(f => f.Resumen)], hayMas ? filas[limite - 1].Secuencia : null);
    }

    public async Task<IReadOnlyList<ResumenSolicitud>> AvisosPendientesAsync(int limite, CancellationToken cancelacion = default) =>
        await contexto.Solicitudes.AsNoTracking()
            .Where(s => s.AvisoPendiente)
            .OrderBy(s => EF.Property<long>(s, "Secuencia"))
            .Take(Math.Clamp(limite, 1, LimiteMaximo))
            .Select(s => new ResumenSolicitud(
                s.Id, s.Canal, s.Contacto, s.Mensaje.Substring(0, LongitudExtracto), s.RecibidaEn, s.Estado,
                s.Categoria, s.Urgencia, s.MotivoRevision, s.Responsable, s.PosibleDuplicadoDe))
            .ToListAsync(cancelacion);

    /// <summary>Incluye los estados sin ninguna solicitud.</summary>
    public async Task<IReadOnlyDictionary<EstadoSolicitud, int>> TotalesAsync(CancellationToken cancelacion = default)
    {
        var totales = await contexto.Solicitudes.GroupBy(s => s.Estado)
            .Select(g => new { Estado = g.Key, Total = g.Count() })
            .ToDictionaryAsync(g => g.Estado, g => g.Total, cancelacion);
        return Enum.GetValues<EstadoSolicitud>().ToDictionary(e => e, e => totales.GetValueOrDefault(e));
    }

    /// <param name="dia">Cualquier día de la semana que se quiere consultar.</param>
    public async Task<InformeSemanal> InformeAsync(DateOnly dia, TimeZoneInfo zona, CancellationToken cancelacion = default)
    {
        var lunes = dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7));
        var (desde, hasta) = (Medianoche(lunes), Medianoche(lunes.AddDays(7)));
        var deLaSemana = contexto.Solicitudes.Where(s => s.RecibidaEn >= desde && s.RecibidaEn < hasta);

        var porCategoria = await deLaSemana
            .GroupBy(s => s.Categoria)
            .Select(g => new TotalPorCategoria(g.Key, g.Count()))
            .ToListAsync(cancelacion);
        var pendientes = await contexto.Solicitudes.CountAsync(s => s.Estado != EstadoSolicitud.Cerrada, cancelacion);
        var corregidas = await contexto.Solicitudes.CountAsync(
            s => s.Cambios.Any(c => c.Fecha >= desde && c.Fecha < hasta), cancelacion);

        return new InformeSemanal(
            lunes, lunes.AddDays(6), porCategoria.Sum(c => c.Total),
            [.. porCategoria.OrderByDescending(c => c.Total).ThenBy(c => c.Categoria)], pendientes, corregidas);

        DateTimeOffset Medianoche(DateOnly fecha)
        {
            var local = fecha.ToDateTime(TimeOnly.MinValue);
            return new DateTimeOffset(local, zona.GetUtcOffset(local)).ToUniversalTime();
        }
    }
}
