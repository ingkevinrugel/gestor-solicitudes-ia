using GestorSolicitudes.Nucleo;
using static GestorSolicitudes.Pruebas.Apoyo;

namespace GestorSolicitudes.Pruebas;

public class ClasificacionPruebas
{
    private static readonly Propuesta Buena = new("retraso", "alta", false);
    private static readonly Propuesta Mala = new("urgentísimo", "alta", false);

    private static async Task<Solicitud> Clasificar(ClasificadorFalso ia, string mensaje = "Mi pedido no ha llegado", Catalogo? catalogo = null)
    {
        var solicitud = Nueva(mensaje);
        var servicio = new ServicioClasificacion(ia, TimeProvider.System, new() { EsperaInicial = TimeSpan.Zero });
        await servicio.ClasificarAsync(solicitud, catalogo ?? Atencion);
        return solicitud;
    }

    [Fact]
    public async Task Acepta_una_propuesta_valida_y_guarda_el_intento()
    {
        var solicitud = await Clasificar(new(Buena));
        Assert.Equal((EstadoSolicitud.Clasificada, "retraso", "alta"), (solicitud.Estado, solicitud.Categoria, solicitud.Urgencia));
        Assert.Equal(ResultadoIntento.Valido, Assert.Single(solicitud.Intentos).Resultado);
    }

    [Theory]
    [InlineData("otra", false, "¿Qué horario tenéis?", MotivoRevision.CategoriaExigeRevision)]
    [InlineData("retraso", true, "No funciona.", MotivoRevision.MensajeAmbiguo)]
    [InlineData("factura", false, "Hablaré con mi ABOGADO.", MotivoRevision.ExpresionSensible)]
    public async Task Pasa_a_revision_segun_las_reglas(string categoria, bool ambigua, string mensaje, MotivoRevision motivo)
    {
        var solicitud = await Clasificar(new(new Propuesta(categoria, "media", ambigua)), mensaje);
        Assert.Equal((EstadoSolicitud.EnRevision, motivo), (solicitud.Estado, solicitud.MotivoRevision));
        Assert.Equal(categoria, solicitud.Categoria);
    }

    [Fact]
    public void La_IA_puede_pedir_una_revision_pero_no_evitarla()
    {
        Assert.Equal(MotivoRevision.MensajeDelicado, Evaluador.Evaluar("Es peligroso", Buena with { Delicada = true }, Atencion).Motivo);
        Assert.Equal(MotivoRevision.ExpresionSensible, Evaluador.Evaluar("Sale humo", Buena, Atencion).Motivo);
    }

    [Fact]
    public void Las_expresiones_solo_coinciden_con_palabras_completas() =>
        Assert.False(Evaluador.Evaluar("Con buen humor", Buena, Atencion).RequiereRevision);

    [Fact]
    public async Task Una_respuesta_no_valida_se_intenta_otra_vez()
    {
        var ia = new ClasificadorFalso(Mala, Buena);
        Assert.Equal(EstadoSolicitud.Clasificada, (await Clasificar(ia)).Estado);
        Assert.Equal(2, ia.Llamadas);
    }

    [Fact]
    public async Task Dos_respuestas_no_validas_pasan_a_revision()
    {
        var solicitud = await Clasificar(new(Mala, new Propuesta(null, null, false)));
        Assert.Equal(MotivoRevision.RespuestaNoValida, solicitud.MotivoRevision);
    }

    [Fact]
    public async Task Con_el_modelo_apagado_hace_tres_intentos_y_pasa_a_revision()
    {
        var ia = new ClasificadorFalso(null, null, null);
        var solicitud = await Clasificar(ia);
        Assert.Equal((3, MotivoRevision.ClasificadorNoDisponible), (ia.Llamadas, solicitud.MotivoRevision));
        Assert.All(solicitud.Intentos, i => Assert.Equal(ResultadoIntento.NoDisponible, i.Resultado));
    }

    [Fact]
    public async Task Cancelar_no_cambia_el_estado()
    {
        var solicitud = Nueva();
        var servicio = new ServicioClasificacion(new ClasificadorFalso(Buena), TimeProvider.System, new());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => servicio.ClasificarAsync(solicitud, Atencion, new CancellationToken(true)));
        Assert.Equal(EstadoSolicitud.Recibida, solicitud.Estado);
    }

    [Fact]
    public async Task Otro_negocio_funciona_cambiando_solo_el_catalogo()
    {
        var informatica = new Catalogo([new("accesos", "sistemas"), new("equipos", "soporte")], ["critica", "normal"], ["virus"]);

        var normal = await Clasificar(new(new Propuesta("accesos", "normal", false)), "No puedo entrar en el correo", informatica);
        normal.Asignar(informatica);
        Assert.Equal("sistemas", normal.Responsable);

        var sensible = await Clasificar(new(new Propuesta("equipos", "critica", false)), "Creo que tengo un virus", informatica);
        Assert.Equal(EstadoSolicitud.EnRevision, sensible.Estado);
    }
}
