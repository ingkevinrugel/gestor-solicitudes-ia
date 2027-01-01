using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Api;

public sealed record NuevaSolicitud(string? Canal, string? IdExterno, string? Contacto, string? Mensaje);

/// <param name="Guardar">Si se indica, la IA podrá usar este texto con otros clientes.</param>
/// <param name="Categoria">Con la urgencia, confirma o corrige la clasificación antes de contestar. Hace falta si está en revisión.</param>
public sealed record Respuesta(
    string? Texto, string? Persona, RespuestaPreparada? Guardar = null, string? Categoria = null, string? Urgencia = null);

public sealed record Correccion(string? Categoria, string? Urgencia, string? Persona);

public sealed record DatosCatalogo(
    IReadOnlyList<Categoria>? Categorias, IReadOnlyList<string>? Urgencias, IReadOnlyList<string>? ExpresionesDeRevision,
    string? Guia = null, string? Version = null, IReadOnlyList<RespuestaPreparada>? Respuestas = null)
{
    public static DatosCatalogo Desde(Catalogo catalogo) =>
        new([.. catalogo.Categorias], [.. catalogo.Urgencias], catalogo.ExpresionesDeRevision, catalogo.Guia, RepositorioCatalogo.Version(catalogo),
            catalogo.Respuestas);

    public Catalogo ACatalogo() => new(Categorias ?? [], Urgencias ?? [], ExpresionesDeRevision, Guia, Respuestas);
}

public sealed record DetalleSolicitud(
    Guid Id, string Canal, string IdExterno, string Contacto, string Mensaje, DateTimeOffset RecibidaEn,
    EstadoSolicitud Estado, string? Categoria, string? Urgencia, MotivoRevision? MotivoRevision, string? Responsable,
    Guid? PosibleDuplicadoDe, IReadOnlyList<CambioClasificacion> Cambios, IReadOnlyList<IntentoClasificacion> Intentos,
    IReadOnlyList<MensajeAlCliente> Mensajes, bool AdmiteRespuesta, string? Sugerencia)
{
    public static DetalleSolicitud Desde(Solicitud s) => new(
        s.Id, s.Canal, s.IdExterno, s.Contacto, s.Mensaje, s.RecibidaEn, s.Estado, s.Categoria, s.Urgencia,
        s.MotivoRevision, s.Responsable, s.PosibleDuplicadoDe, s.Cambios, s.Intentos,
        s.Mensajes, s.Correo is not null, s.Sugerencia);
}
