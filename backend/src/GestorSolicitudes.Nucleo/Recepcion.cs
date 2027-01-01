namespace GestorSolicitudes.Nucleo;

/// <summary>Punto de extensión: dónde se guardan las solicitudes.</summary>
public interface IRepositorioSolicitudes
{
    Task<Solicitud?> BuscarAsync(Guid id, CancellationToken cancelacion = default);
    Task<Solicitud?> BuscarPorMensajeAsync(long mensaje, CancellationToken cancelacion = default);
    Task<Solicitud?> BuscarPorEnvioAsync(string canal, string idExterno, CancellationToken cancelacion = default);

    /// <summary>La solicitud más reciente con la misma huella recibida desde esa fecha.</summary>
    Task<Guid?> BuscarRepetidaAsync(string huella, DateTimeOffset desde, CancellationToken cancelacion = default);

    /// <returns><c>false</c> si ese envío ya estaba guardado.</returns>
    Task<bool> AgregarAsync(Solicitud solicitud, CancellationToken cancelacion = default);

    /// <exception cref="ConflictoDeEdicionException">Otra persona o proceso la cambió antes.</exception>
    Task GuardarAsync(CancellationToken cancelacion = default);
}

public sealed class ConflictoDeEdicionException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);

public sealed record ResultadoRecepcion(Solicitud? Solicitud, bool YaExistia, IReadOnlyList<string> Errores);

/// <summary>Valida y guarda cada envío una sola vez, antes de llamar a la IA.</summary>
public sealed class ServicioRecepcion(IRepositorioSolicitudes repositorio, TimeProvider reloj)
{
    public static readonly TimeSpan PlazoDeRepeticion = TimeSpan.FromHours(24);

    public async Task<ResultadoRecepcion> RecibirAsync(
        string? canal, string? idExterno, string? contacto, string? mensaje, CancellationToken cancelacion = default)
    {
        var ahora = reloj.GetUtcNow();
        var (solicitud, errores) = Solicitud.Crear(canal, idExterno, contacto, mensaje, ahora);
        if (solicitud is null)
            return new ResultadoRecepcion(null, false, errores);

        var existente = await repositorio.BuscarPorEnvioAsync(solicitud.Canal, solicitud.IdExterno, cancelacion);
        if (existente is not null)
            return new ResultadoRecepcion(existente, true, []);

        if (await repositorio.BuscarRepetidaAsync(solicitud.Huella, ahora - PlazoDeRepeticion, cancelacion) is { } original)
            solicitud.MarcarPosibleDuplicado(original);

        if (await repositorio.AgregarAsync(solicitud, cancelacion))
            return new ResultadoRecepcion(solicitud, false, []);

        // El mismo envío llegó a la vez por otro lado y se guardó primero.
        existente = await repositorio.BuscarPorEnvioAsync(solicitud.Canal, solicitud.IdExterno, cancelacion);
        return new ResultadoRecepcion(existente, true, []);
    }
}
