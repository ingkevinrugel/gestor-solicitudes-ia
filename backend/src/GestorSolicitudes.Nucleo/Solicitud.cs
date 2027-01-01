namespace GestorSolicitudes.Nucleo;

public enum EstadoSolicitud { Recibida, Clasificada, EnRevision, Asignada, Cerrada }

public sealed record CambioClasificacion(
    string Persona, DateTimeOffset Fecha,
    string? CategoriaAnterior, string? UrgenciaAnterior,
    string CategoriaNueva, string UrgenciaNueva);

public sealed record ResultadoCreacion(Solicitud? Solicitud, IReadOnlyList<string> Errores);

public sealed class TransicionNoPermitidaException(EstadoSolicitud estado, string accion)
    : InvalidOperationException($"No se puede {accion} una solicitud en estado {estado}.");

public sealed class Solicitud
{
    public const int LongitudMaximaMensaje = 10_000;
    public const int LongitudMaximaDato = 320;

    private readonly List<CambioClasificacion> _cambios = [];
    private readonly List<IntentoClasificacion> _intentos = [];

    private Solicitud(string canal, string idExterno, string contacto, string mensaje, DateTimeOffset recibidaEn)
    {
        Id = Guid.CreateVersion7(recibidaEn);
        Canal = canal;
        IdExterno = idExterno;
        Contacto = contacto;
        Mensaje = mensaje;
        RecibidaEn = recibidaEn;
        Huella = Texto.Huella(contacto, mensaje);
    }

    public Guid Id { get; }
    public string Canal { get; }
    public string IdExterno { get; }
    public string Contacto { get; }
    public string Mensaje { get; }
    public DateTimeOffset RecibidaEn { get; }

    /// <summary>Igual cuando el mismo contacto repite el mismo texto.</summary>
    public string Huella { get; }

    /// <summary>Solicitud anterior con el mismo contacto y texto. Es un aviso: no se descarta ninguna.</summary>
    public Guid? PosibleDuplicadoDe { get; private set; }

    public EstadoSolicitud Estado { get; private set; } = EstadoSolicitud.Recibida;
    public string? Categoria { get; private set; }
    public string? Urgencia { get; private set; }
    public MotivoRevision? MotivoRevision { get; private set; }
    public string? Responsable { get; private set; }

    /// <summary>Alguien tiene que atenderla y todavía no se le ha avisado.</summary>
    public bool AvisoPendiente { get; private set; }

    public IReadOnlyList<CambioClasificacion> Cambios => _cambios;
    public IReadOnlyList<IntentoClasificacion> Intentos => _intentos;

    public static ResultadoCreacion Crear(
        string? canal, string? idExterno, string? contacto, string? mensaje, DateTimeOffset recibidaEn)
    {
        var errores = new List<string>();
        Validar(canal, "canal", LongitudMaximaDato);
        Validar(idExterno, "identificador externo", LongitudMaximaDato);
        Validar(contacto, "contacto", LongitudMaximaDato);
        Validar(mensaje, "mensaje", LongitudMaximaMensaje);

        return errores.Count > 0
            ? new ResultadoCreacion(null, errores)
            : new ResultadoCreacion(
                new Solicitud(canal!.Trim(), idExterno!.Trim(), contacto!.Trim(), mensaje!.Trim(), recibidaEn), []);

        void Validar(string? valor, string nombre, int maximo)
        {
            if (string.IsNullOrWhiteSpace(valor))
                errores.Add($"Falta el {nombre}.");
            else if (valor.Trim().Length > maximo)
                errores.Add($"El {nombre} supera los {maximo} caracteres.");
        }
    }

    public void MarcarPosibleDuplicado(Guid original) => PosibleDuplicadoDe = original;

    public void RegistrarIntento(IntentoClasificacion intento) => _intentos.Add(intento);

    public void AplicarDecision(Decision decision)
    {
        Exigir(Estado == EstadoSolicitud.Recibida, "clasificar");
        if (!decision.RequiereRevision && (decision.Categoria is null || decision.Urgencia is null))
            throw new ArgumentException("Una decisión sin revisión necesita categoría y urgencia.", nameof(decision));

        Categoria = decision.Categoria;
        Urgencia = decision.Urgencia;
        MotivoRevision = decision.Motivo;
        Estado = decision.RequiereRevision ? EstadoSolicitud.EnRevision : EstadoSolicitud.Clasificada;
        AvisoPendiente = decision.RequiereRevision;
    }

    /// <summary>La decisión de una persona manda. Si ya estaba asignada, hay que asignarla de nuevo.</summary>
    public void Corregir(string categoria, string urgencia, string persona, Catalogo catalogo, DateTimeOffset fecha)
    {
        Exigir(Estado != EstadoSolicitud.Cerrada, "corregir");
        if (string.IsNullOrWhiteSpace(persona) || persona.Trim().Length > LongitudMaximaDato)
            throw new DatoNoValidoException($"Hace falta el nombre de la persona, de hasta {LongitudMaximaDato} caracteres.");
        var nuevaCategoria = catalogo.BuscarCategoria(categoria)?.Codigo
            ?? throw new DatoNoValidoException($"La categoría «{categoria}» no existe.");
        var nuevaUrgencia = catalogo.BuscarUrgencia(urgencia)
            ?? throw new DatoNoValidoException($"La urgencia «{urgencia}» no existe.");

        _cambios.Add(new CambioClasificacion(persona.Trim(), fecha, Categoria, Urgencia, nuevaCategoria, nuevaUrgencia));
        Categoria = nuevaCategoria;
        Urgencia = nuevaUrgencia;
        MotivoRevision = null;
        Responsable = null;
        Estado = EstadoSolicitud.Clasificada;
        AvisoPendiente = false;
    }

    public void Asignar(Catalogo catalogo)
    {
        Exigir(Estado == EstadoSolicitud.Clasificada, "asignar");
        Responsable = catalogo.BuscarCategoria(Categoria)?.Responsable
            ?? throw new DatoNoValidoException($"La categoría «{Categoria}» ya no existe.");
        Estado = EstadoSolicitud.Asignada;
        AvisoPendiente = true;
    }

    public void Cerrar()
    {
        Exigir(Estado == EstadoSolicitud.Asignada, "cerrar");
        Estado = EstadoSolicitud.Cerrada;
        AvisoPendiente = false;
    }

    /// <param name="avisado">Estado del que se avisó. Si ya es otro, ese aviso no sirve para el actual.</param>
    public void MarcarAvisada(EstadoSolicitud avisado)
    {
        if (Estado == avisado) AvisoPendiente = false;
    }

    private void Exigir(bool permitido, string accion)
    {
        if (!permitido) throw new TransicionNoPermitidaException(Estado, accion);
    }
}
