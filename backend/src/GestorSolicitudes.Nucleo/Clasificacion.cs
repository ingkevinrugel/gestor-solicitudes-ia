namespace GestorSolicitudes.Nucleo;

/// <summary>Lo que propone la IA, sin validar. Puede pedir una revisión humana, pero no evitarla.</summary>
public sealed record Propuesta(string? Categoria, string? Urgencia, bool Ambigua, bool Delicada = false);

public enum MotivoRevision
{
    ClasificadorNoDisponible,
    RespuestaNoValida,
    MensajeAmbiguo,
    MensajeDelicado,
    CategoriaExigeRevision,
    ExpresionSensible
}

/// <summary>Decisión del núcleo. Con motivo, la clasificación es solo una sugerencia para la persona.</summary>
public sealed record Decision(string? Categoria, string? Urgencia, MotivoRevision? Motivo)
{
    public bool RequiereRevision => Motivo is not null;
}

public enum ResultadoIntento { Valido, RespuestaNoValida, NoDisponible }

public sealed record IntentoClasificacion(
    string Modelo, string VersionInstrucciones, DateTimeOffset Inicio, TimeSpan Duracion, ResultadoIntento Resultado);

/// <summary>Punto de extensión: cada modelo o proveedor de IA lo implementa.</summary>
public interface IClasificador
{
    string Modelo { get; }

    /// <summary>Identifica las instrucciones exactas que recibe el modelo con ese catálogo.</summary>
    string VersionInstrucciones(Catalogo catalogo);

    /// <exception cref="ClasificadorNoDisponibleException">El modelo no responde.</exception>
    Task<Propuesta> ClasificarAsync(string mensaje, Catalogo catalogo, CancellationToken cancelacion);
}

public sealed class ClasificadorNoDisponibleException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);

/// <summary>Reglas que deciden si se acepta la propuesta de la IA o la revisa una persona.</summary>
public static class Evaluador
{
    public static Decision Evaluar(string mensaje, Propuesta propuesta, Catalogo catalogo)
    {
        var categoria = catalogo.BuscarCategoria(propuesta.Categoria);
        var urgencia = catalogo.BuscarUrgencia(propuesta.Urgencia);

        MotivoRevision? motivo =
            categoria is null || urgencia is null ? MotivoRevision.RespuestaNoValida
            : catalogo.ExpresionesDeRevision.Any(e => Texto.ContieneExpresion(mensaje, e)) ? MotivoRevision.ExpresionSensible
            : propuesta.Ambigua ? MotivoRevision.MensajeAmbiguo
            : propuesta.Delicada ? MotivoRevision.MensajeDelicado
            : categoria.ExigeRevision ? MotivoRevision.CategoriaExigeRevision
            : null;

        return new Decision(categoria?.Codigo, urgencia, motivo);
    }
}
