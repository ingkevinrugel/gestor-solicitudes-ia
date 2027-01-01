using System.Net.Mail;

namespace GestorSolicitudes.Nucleo;

public enum EstadoSolicitud { Recibida, Clasificada, EnRevision, Asignada, Cerrada }

public sealed record CambioClasificacion(
    string Persona, DateTimeOffset Fecha,
    string? CategoriaAnterior, string? UrgenciaAnterior,
    string CategoriaNueva, string UrgenciaNueva);

public enum TipoMensaje
{
    /// <summary>La eligió la IA y el dato salió de un sistema.</summary>
    Automatica,
    /// <summary>Dice al cliente que le contestará una persona.</summary>
    Espera,
    Persona
}

/// <summary>Correo al cliente, tal como se envía.</summary>
public sealed class MensajeAlCliente
{
    public long Id { get; private set; }
    public required TipoMensaje Tipo { get; init; }
    public required string Texto { get; init; }
    public required DateTimeOffset Fecha { get; init; }

    /// <summary>La respuesta que eligió la IA, o la persona que lo escribió.</summary>
    public string? Autor { get; init; }
    public DateTimeOffset? EnviadoEn { get; internal set; }
}

public sealed record ResultadoCreacion(Solicitud? Solicitud, IReadOnlyList<string> Errores);

public sealed class TransicionNoPermitidaException(EstadoSolicitud estado, string accion)
    : InvalidOperationException($"No se puede {accion} una solicitud en estado {estado}.");

public sealed class Solicitud
{
    public const int LongitudMaximaMensaje = 10_000;
    public const int LongitudMaximaDato = 320;
    public const int LongitudMaximaRespuesta = 4_000;

    private readonly List<CambioClasificacion> _cambios = [];
    private readonly List<IntentoClasificacion> _intentos = [];
    private readonly List<MensajeAlCliente> _mensajes = [];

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

    /// <summary>El contacto, si es una dirección de correo. Con un teléfono no se puede contestar por escrito.</summary>
    public string? Correo =>
        Contacto.AsSpan().ContainsAny(" ,;<>\"\r\n") || !MailAddress.TryCreate(Contacto, out var correo) || !correo.Host.Contains('.')
            ? null : Contacto;

    /// <summary>Igual cuando el mismo contacto repite el mismo texto.</summary>
    public string Huella { get; }

    /// <summary>Solicitud anterior con el mismo contacto y texto. Es un aviso: no se descarta ninguna.</summary>
    public Guid? PosibleDuplicadoDe { get; private set; }

    public EstadoSolicitud Estado { get; private set; } = EstadoSolicitud.Recibida;
    public string? Categoria { get; private set; }
    public string? Urgencia { get; private set; }
    public MotivoRevision? MotivoRevision { get; private set; }
    public string? Responsable { get; private set; }

    /// <summary>Lo que una persona contestó a otro cliente en un caso parecido. Solo la ve quien atiende la solicitud.</summary>
    public string? Sugerencia { get; private set; }

    /// <summary>Alguien tiene que atenderla y todavía no se le ha avisado.</summary>
    public bool AvisoPendiente { get; private set; }

    public IReadOnlyList<CambioClasificacion> Cambios => _cambios;
    public IReadOnlyList<IntentoClasificacion> Intentos => _intentos;
    public IReadOnlyList<MensajeAlCliente> Mensajes => _mensajes;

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

    /// <summary>La IA reconoció la pregunta y había un dato para contestarla: nadie tiene que atenderla.</summary>
    public void ContestarSola(string respuesta, string texto, Catalogo catalogo, DateTimeOffset fecha)
    {
        Exigir(Estado == EstadoSolicitud.Clasificada, "contestar");
        Agregar(TipoMensaje.Automatica, texto, respuesta, fecha);
        Asignar(catalogo);
        Cerrar();
    }

    public void AvisarDeEspera(string texto, DateTimeOffset fecha) => Agregar(TipoMensaje.Espera, texto, null, fecha);

    public void Sugerir(string texto) => Sugerencia = texto;

    /// <summary>Una persona contesta, y con eso la solicitud queda cerrada.</summary>
    public void Responder(string? texto, string persona, DateTimeOffset fecha)
    {
        Exigir(Estado == EstadoSolicitud.Asignada, "contestar");
        if (string.IsNullOrWhiteSpace(persona) || persona.Trim().Length > LongitudMaximaDato)
            throw new DatoNoValidoException($"Hace falta el nombre de la persona, de hasta {LongitudMaximaDato} caracteres.");
        Agregar(TipoMensaje.Persona, texto, persona.Trim(), fecha);
        Cerrar();
    }

    public void MarcarEnviado(long mensaje, DateTimeOffset fecha)
    {
        if (_mensajes.Find(m => m.Id == mensaje) is { EnviadoEn: null } pendiente) pendiente.EnviadoEn = fecha;
    }

    private void Agregar(TipoMensaje tipo, string? texto, string? autor, DateTimeOffset fecha)
    {
        if (Correo is null)
            throw new DatoNoValidoException("El cliente no dejó un correo. Llámale y cierra la solicitud.");
        if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length > LongitudMaximaRespuesta)
            throw new DatoNoValidoException($"La respuesta no puede estar vacía ni superar los {LongitudMaximaRespuesta} caracteres.");
        _mensajes.Add(new() { Tipo = tipo, Texto = texto.Trim(), Autor = autor, Fecha = fecha });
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
