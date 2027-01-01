using GestorSolicitudes.Nucleo;
using static GestorSolicitudes.Pruebas.Apoyo;

namespace GestorSolicitudes.Pruebas;

public class RespuestasPruebas
{
    private static readonly Catalogo ConRespuestas = new(
        Atencion.Categorias, Atencion.Urgencias, respuestas: [new("horario", "pregunta el horario", "Abrimos a las 9:00.")]);

    private sealed class Reloj : TimeProvider { public override DateTimeOffset GetUtcNow() => Fecha; }

    private sealed class Elector(string? elegida, bool apagado = false) : IElector
    {
        public IReadOnlyList<Opcion>? Recibidas { get; private set; }
        public Task<string?> ElegirAsync(string mensaje, IReadOnlyList<Opcion> opciones, CancellationToken cancelacion)
        {
            Recibidas = opciones;
            return apagado ? throw new ClasificadorNoDisponibleException("apagado") : Task.FromResult(elegida);
        }
    }

    private sealed class Fuente(string? texto) : IFuenteDeRespuestas
    {
        public Task<IReadOnlyList<Opcion>> OpcionesAsync(CancellationToken cancelacion) =>
            Task.FromResult<IReadOnlyList<Opcion>>([new("dato", "pide un dato"), new("horario", "repetida")]);
        public Task<string?> ResponderAsync(string codigo, Solicitud solicitud, CancellationToken cancelacion) => Task.FromResult(texto);
    }

    private static async Task<Solicitud> Resolver(
        Elector elector, string? dato = null, string urgencia = "media", string contacto = "ana@ejemplo.test", MotivoRevision? motivo = null)
    {
        var solicitud = Nueva(contacto: contacto);
        solicitud.AplicarDecision(new Decision("retraso", urgencia, motivo));
        await new ServicioRespuestas(elector, [new Fuente(dato)], new Reloj(), new()).ResolverAsync(solicitud, ConRespuestas);
        return solicitud;
    }

    private static void EsperaAUnaPersona(Solicitud solicitud, EstadoSolicitud estado = EstadoSolicitud.Asignada)
    {
        Assert.Equal(estado, solicitud.Estado);
        Assert.True(solicitud.AvisoPendiente);
        var mensaje = Assert.Single(solicitud.Mensajes);
        Assert.Equal(TipoMensaje.Espera, mensaje.Tipo);
        Assert.Contains("24 horas", mensaje.Texto);
    }

    [Theory]
    [InlineData("horario", "Abrimos a las 9:00.")]
    [InlineData("dato", "Quedan 5.")]
    public async Task Con_un_dato_contesta_y_cierra_sin_molestar_a_nadie(string elegida, string esperado)
    {
        var elector = new Elector(elegida);
        var solicitud = await Resolver(elector, "Quedan 5.");

        Assert.Equal((EstadoSolicitud.Cerrada, false), (solicitud.Estado, solicitud.AvisoPendiente));
        var mensaje = Assert.Single(solicitud.Mensajes);
        Assert.Equal((TipoMensaje.Automatica, elegida), (mensaje.Tipo, mensaje.Autor));
        Assert.Contains(esperado, mensaje.Texto);
        Assert.Contains("automática", mensaje.Texto);
        Assert.Equal(["horario", "dato"], elector.Recibidas!.Select(o => o.Codigo));
    }

    [Fact]
    public async Task Sin_respuesta_sin_dato_o_sin_IA_avisa_de_la_espera()
    {
        EsperaAUnaPersona(await Resolver(new Elector(null)));
        EsperaAUnaPersona(await Resolver(new Elector("dato")));
        EsperaAUnaPersona(await Resolver(new Elector("inventada")));
        EsperaAUnaPersona(await Resolver(new Elector(null, apagado: true)));
    }

    [Fact]
    public async Task Lo_urgente_y_lo_dudoso_no_se_preguntan_a_la_IA()
    {
        var elector = new Elector("horario");
        EsperaAUnaPersona(await Resolver(elector, urgencia: "alta"));
        EsperaAUnaPersona(await Resolver(elector, motivo: MotivoRevision.MensajeAmbiguo), EstadoSolicitud.EnRevision);
        Assert.Null(elector.Recibidas);
    }

    [Theory]
    [InlineData("600 123 456")]
    [InlineData("ana@ejemplo")]
    [InlineData("ana@ejemplo.test, luis@ejemplo.test")]
    [InlineData("Ana <ana@ejemplo.test>")]
    public async Task Sin_un_correo_claro_atiende_una_persona_y_no_se_escribe_a_nadie(string contacto)
    {
        var solicitud = await Resolver(new Elector("horario"), contacto: contacto);
        Assert.Equal((EstadoSolicitud.Asignada, true), (solicitud.Estado, solicitud.AvisoPendiente));
        Assert.Empty(solicitud.Mensajes);
        Assert.Throws<DatoNoValidoException>(() => solicitud.Responder("Hola", "Marta", Fecha));
    }

    [Fact]
    public async Task Cuando_contesta_una_persona_se_cierra()
    {
        var solicitud = await Resolver(new Elector(null));
        Assert.Throws<DatoNoValidoException>(() => solicitud.Responder(" ", "Marta", Fecha));
        Assert.Throws<DatoNoValidoException>(() => solicitud.Responder(new string('a', Solicitud.LongitudMaximaRespuesta + 1), "Marta", Fecha));
        Assert.Equal(EstadoSolicitud.Asignada, solicitud.Estado);

        solicitud.Responder(" Sale mañana. ", "Marta", Fecha);
        Assert.Equal(("Sale mañana.", "Marta", EstadoSolicitud.Cerrada), (solicitud.Mensajes[1].Texto, solicitud.Mensajes[1].Autor, solicitud.Estado));
        Assert.Throws<TransicionNoPermitidaException>(() => solicitud.Responder("Otra vez", "Marta", Fecha));
    }

    [Fact]
    public void El_catalogo_rechaza_respuestas_incompletas_o_repetidas()
    {
        static Catalogo Con(params (string Codigo, string Cuando, string Texto)[] r) =>
            new(Atencion.Categorias, Atencion.Urgencias, respuestas: [.. r.Select(x => new RespuestaPreparada(x.Codigo, x.Cuando, x.Texto))]);
        Assert.Throws<DatoNoValidoException>(() => Con(("a", " ", "x")));
        Assert.Throws<DatoNoValidoException>(() => Con(("a", "x", "")));
        Assert.Throws<DatoNoValidoException>(() => Con(("a", "x", "y"), ("A", "x", "y")));
        Assert.Throws<DatoNoValidoException>(() => Con((Catalogo.Ninguna, "x", "y")));
    }
}
