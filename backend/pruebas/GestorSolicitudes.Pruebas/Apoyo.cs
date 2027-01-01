using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Pruebas;

internal static class Apoyo
{
    public static readonly DateTimeOffset Fecha = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    public static readonly Catalogo Atencion = new(
        [new("retraso", "logistica"), new("factura", "administracion"), new("otra", "atencion", ExigeRevision: true)],
        ["alta", "media", "baja"],
        ["abogado", "humo"]);

    public static Solicitud Nueva(string mensaje = "Mi pedido no ha llegado", string contacto = "ana@ejemplo.test") =>
        Solicitud.Crear("formulario", "1", contacto, mensaje, Fecha).Solicitud!;
}

/// <summary>Devuelve las respuestas en orden; <c>null</c> simula que el modelo no responde.</summary>
internal sealed class ClasificadorFalso(params Propuesta?[] respuestas) : IClasificador
{
    public int Llamadas { get; private set; }
    public string Modelo => "falso";
    public string VersionInstrucciones(Catalogo catalogo) => "1";

    public Task<Propuesta> ClasificarAsync(string mensaje, Catalogo catalogo, CancellationToken cancelacion)
    {
        cancelacion.ThrowIfCancellationRequested();
        return Task.FromResult(respuestas[Llamadas++] ?? throw new ClasificadorNoDisponibleException("apagado"));
    }
}
