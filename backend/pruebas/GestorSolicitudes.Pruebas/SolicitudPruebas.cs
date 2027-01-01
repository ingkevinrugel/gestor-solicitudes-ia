using GestorSolicitudes.Nucleo;
using static GestorSolicitudes.Pruebas.Apoyo;

namespace GestorSolicitudes.Pruebas;

public class SolicitudPruebas
{
    private static Solicitud Clasificada()
    {
        var solicitud = Nueva();
        solicitud.AplicarDecision(new Decision("retraso", "media", null));
        return solicitud;
    }

    [Fact]
    public void Sin_contacto_ni_mensaje_indica_los_dos_motivos()
    {
        var resultado = Solicitud.Crear("correo", "1", " ", null, Fecha);
        Assert.Null(resultado.Solicitud);
        Assert.Equal(["Falta el contacto.", "Falta el mensaje."], resultado.Errores);
    }

    [Fact]
    public void Rechaza_mensajes_demasiado_largos()
    {
        var maximo = new string('a', Solicitud.LongitudMaximaMensaje);
        Assert.NotNull(Solicitud.Crear("correo", "1", "a@b.test", maximo, Fecha).Solicitud);
        Assert.Null(Solicitud.Crear("correo", "1", "a@b.test", maximo + "a", Fecha).Solicitud);
    }

    [Fact]
    public void La_huella_detecta_el_mismo_texto_del_mismo_contacto()
    {
        Assert.Equal(Nueva("¿Cuándo  sale?").Huella, Nueva("¿cuando sale?", "ANA@ejemplo.test").Huella);
        Assert.NotEqual(Nueva("¿Cuándo sale?").Huella, Nueva("¿Cuándo sale?", "luis@ejemplo.test").Huella);
    }

    [Fact]
    public void Recorre_los_estados_hasta_cerrarse()
    {
        var solicitud = Clasificada();
        solicitud.Asignar(Atencion);
        Assert.Equal("logistica", solicitud.Responsable);
        solicitud.Cerrar();
        Assert.Equal(EstadoSolicitud.Cerrada, solicitud.Estado);
    }

    [Fact]
    public void No_permite_saltarse_pasos()
    {
        Assert.Throws<TransicionNoPermitidaException>(() => Nueva().Asignar(Atencion));
        Assert.Throws<TransicionNoPermitidaException>(() => Clasificada().Cerrar());
        Assert.Throws<TransicionNoPermitidaException>(() => Clasificada().AplicarDecision(new Decision("factura", "alta", null)));
    }

    [Fact]
    public void En_revision_no_se_asigna_hasta_que_decide_una_persona()
    {
        var solicitud = Nueva();
        solicitud.AplicarDecision(new Decision("retraso", "baja", MotivoRevision.MensajeAmbiguo));
        Assert.Throws<TransicionNoPermitidaException>(() => solicitud.Asignar(Atencion));

        solicitud.Corregir("FACTURA", "alta", "Marta", Atencion, Fecha);
        solicitud.Asignar(Atencion);

        Assert.Equal("administracion", solicitud.Responsable);
        Assert.Null(solicitud.MotivoRevision);
        Assert.Equal(new CambioClasificacion("Marta", Fecha, "retraso", "baja", "factura", "alta"), Assert.Single(solicitud.Cambios));
    }

    [Fact]
    public void Corregir_una_asignada_obliga_a_asignarla_de_nuevo()
    {
        var solicitud = Clasificada();
        solicitud.Asignar(Atencion);
        solicitud.Corregir("factura", "media", "Marta", Atencion, Fecha);
        Assert.Equal(EstadoSolicitud.Clasificada, solicitud.Estado);
        Assert.Null(solicitud.Responsable);
    }

    [Fact]
    public void Solo_hay_aviso_pendiente_cuando_alguien_tiene_que_atenderla()
    {
        var solicitud = Nueva();
        Assert.False(solicitud.AvisoPendiente);
        solicitud.AplicarDecision(new Decision("retraso", "baja", MotivoRevision.MensajeAmbiguo));
        Assert.True(solicitud.AvisoPendiente);

        solicitud.Corregir("factura", "alta", "Marta", Atencion, Fecha);
        Assert.False(solicitud.AvisoPendiente);
        solicitud.Asignar(Atencion);
        solicitud.MarcarAvisada(EstadoSolicitud.EnRevision); // Llega tarde el aviso de la revisión.
        Assert.True(solicitud.AvisoPendiente);
        solicitud.MarcarAvisada(EstadoSolicitud.Asignada);
        Assert.False(solicitud.AvisoPendiente);
    }

    [Fact]
    public void Una_correccion_no_valida_no_cambia_nada()
    {
        var solicitud = Clasificada();
        Assert.Throws<DatoNoValidoException>(() => solicitud.Corregir("inventada", "alta", "Marta", Atencion, Fecha));
        Assert.Throws<DatoNoValidoException>(() => solicitud.Corregir("factura", "alta", " ", Atencion, Fecha));
        Assert.Throws<DatoNoValidoException>(() => solicitud.Corregir("factura", "alta", new string('m', 321), Atencion, Fecha));
        Assert.Equal("retraso", solicitud.Categoria);
        Assert.Empty(solicitud.Cambios);
    }
}
