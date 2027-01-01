namespace GestorSolicitudes.Nucleo;

/// <summary>Texto que se envía tal cual cuando la IA reconoce la pregunta.</summary>
/// <param name="Cuando">Explica a la IA en qué caso elegirla.</param>
public sealed record RespuestaPreparada(string Codigo, string Cuando, string Texto);

/// <summary>Una de las respuestas entre las que puede elegir la IA.</summary>
public sealed record Opcion(string Codigo, string Cuando);

/// <summary>Punto de extensión: elige una respuesta de la lista. Nunca la redacta.</summary>
public interface IElector
{
    /// <returns>El código elegido, o nulo si ninguna contesta todo lo que pide el mensaje.</returns>
    /// <exception cref="ClasificadorNoDisponibleException">El modelo no responde.</exception>
    Task<string?> ElegirAsync(string mensaje, IReadOnlyList<Opcion> opciones, CancellationToken cancelacion);
}

/// <summary>Punto de extensión: un sistema del que salen datos para contestar, como pedidos o existencias.</summary>
public interface IFuenteDeRespuestas
{
    Task<IReadOnlyList<Opcion>> OpcionesAsync(CancellationToken cancelacion);

    /// <returns>El texto con el dato real, o nulo si no hay dato o debe verlo una persona.</returns>
    Task<string?> ResponderAsync(string codigo, Solicitud solicitud, CancellationToken cancelacion);
}

/// <summary>Textos comunes de los correos al cliente.</summary>
public sealed record OpcionesRespuestas
{
    public string Saludo { get; init; } = "Hola:";
    public string Espera { get; init; } = "Hemos recibido tu mensaje y ya hemos informado a una persona de nuestro equipo. Te contestará en las próximas 24 horas.";
    public string PieAutomatico { get; init; } = "Esta respuesta es automática. Si necesitas algo más, envíanos otra solicitud.";
    public string Despedida { get; init; } = "Un saludo.";
}

/// <summary>
/// Contesta al cliente cuando hay un dato para hacerlo. Si no, deja la solicitud a una persona y avisa al cliente de la espera.
/// </summary>
public sealed class ServicioRespuestas(
    IElector elector, IEnumerable<IFuenteDeRespuestas> fuentes, TimeProvider reloj, OpcionesRespuestas textos)
{
    public async Task ResolverAsync(Solicitud solicitud, Catalogo catalogo, CancellationToken cancelacion = default)
    {
        if (solicitud.Estado == EstadoSolicitud.Clasificada)
        {
            if (PuedeContestarse(solicitud, catalogo) && await BuscarAsync(solicitud, catalogo, cancelacion) is var (codigo, texto))
            {
                solicitud.ContestarSola(codigo, Componer(texto, textos.PieAutomatico), catalogo, reloj.GetUtcNow());
                return;
            }
            solicitud.Asignar(catalogo);
        }
        if (solicitud.Correo is not null)
            solicitud.AvisarDeEspera(Componer(textos.Espera), reloj.GetUtcNow());
    }

    /// <summary>Lo más urgente lo ve siempre una persona, aunque haya un dato para contestar.</summary>
    private static bool PuedeContestarse(Solicitud solicitud, Catalogo catalogo) =>
        solicitud.Correo is not null && (catalogo.Urgencias.Count == 1 || solicitud.Urgencia != catalogo.Urgencias.First());

    private async Task<(string Codigo, string Texto)?> BuscarAsync(Solicitud solicitud, Catalogo catalogo, CancellationToken cancelacion)
    {
        var opciones = new List<Opcion>();
        var respuestas = new Dictionary<string, Func<Task<string?>>>();
        void Agregar(Opcion opcion, Func<Task<string?>> responder)
        {
            if (respuestas.TryAdd(opcion.Codigo, responder)) opciones.Add(opcion);
        }

        foreach (var preparada in catalogo.Respuestas)
            Agregar(new(preparada.Codigo, preparada.Cuando), () => Task.FromResult<string?>(preparada.Texto));
        foreach (var fuente in fuentes)
            foreach (var opcion in await fuente.OpcionesAsync(cancelacion))
                Agregar(opcion, () => fuente.ResponderAsync(opcion.Codigo, solicitud, cancelacion));
        if (opciones.Count == 0) return null;

        string? elegida;
        try
        {
            elegida = await elector.ElegirAsync(solicitud.Mensaje, opciones, cancelacion);
        }
        catch (ClasificadorNoDisponibleException)
        {
            return null; // Sin IA contesta una persona: la solicitud ya está clasificada.
        }
        return elegida is not null && respuestas.TryGetValue(elegida, out var responder) && await responder() is { } texto
            ? (elegida, texto) : null;
    }

    private string Componer(params string[] partes) => string.Join("\n\n", [textos.Saludo, .. partes, textos.Despedida]);
}
