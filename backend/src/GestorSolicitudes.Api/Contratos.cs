using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Api;

public sealed record NuevaSolicitud(string? Canal, string? IdExterno, string? Contacto, string? Mensaje);

public sealed record Correccion(string? Categoria, string? Urgencia, string? Persona);

public sealed record DatosCatalogo(
    IReadOnlyList<Categoria>? Categorias, IReadOnlyList<string>? Urgencias, IReadOnlyList<string>? ExpresionesDeRevision,
    string? Guia = null, string? Version = null)
{
    public static DatosCatalogo Desde(Catalogo catalogo) =>
        new([.. catalogo.Categorias], [.. catalogo.Urgencias], catalogo.ExpresionesDeRevision, catalogo.Guia, RepositorioCatalogo.Version(catalogo));

    public Catalogo ACatalogo() => new(Categorias ?? [], Urgencias ?? [], ExpresionesDeRevision, Guia);
}

public sealed record DetalleSolicitud(
    Guid Id, string Canal, string IdExterno, string Contacto, string Mensaje, DateTimeOffset RecibidaEn,
    EstadoSolicitud Estado, string? Categoria, string? Urgencia, MotivoRevision? MotivoRevision, string? Responsable,
    Guid? PosibleDuplicadoDe, IReadOnlyList<CambioClasificacion> Cambios, IReadOnlyList<IntentoClasificacion> Intentos)
{
    public static DetalleSolicitud Desde(Solicitud s) => new(
        s.Id, s.Canal, s.IdExterno, s.Contacto, s.Mensaje, s.RecibidaEn, s.Estado, s.Categoria, s.Urgencia,
        s.MotivoRevision, s.Responsable, s.PosibleDuplicadoDe, s.Cambios, s.Intentos);
}
