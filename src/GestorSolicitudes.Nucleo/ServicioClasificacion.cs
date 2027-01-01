namespace GestorSolicitudes.Nucleo;

public sealed record OpcionesClasificacion
{
    public int IntentosSiNoResponde { get; init; } = 3;
    public int IntentosSiNoEsValida { get; init; } = 2;
    public TimeSpan EsperaInicial { get; init; } = TimeSpan.FromSeconds(1);
}

/// <summary>Pide la clasificación a la IA. Si falla o no es válida, la solicitud acaba en revisión humana.</summary>
public sealed class ServicioClasificacion(IClasificador clasificador, TimeProvider reloj, OpcionesClasificacion opciones)
{
    public async Task ClasificarAsync(Solicitud solicitud, Catalogo catalogo, CancellationToken cancelacion = default)
    {
        if (solicitud.Estado != EstadoSolicitud.Recibida)
            throw new TransicionNoPermitidaException(solicitud.Estado, "clasificar");

        var sinRespuesta = 0;
        var noValidas = 0;
        while (true)
        {
            var inicio = reloj.GetUtcNow();
            var marca = reloj.GetTimestamp();
            try
            {
                var propuesta = await clasificador.ClasificarAsync(solicitud.Mensaje, catalogo, cancelacion);
                var decision = Evaluador.Evaluar(solicitud.Mensaje, propuesta, catalogo);
                var valida = decision.Motivo != MotivoRevision.RespuestaNoValida;
                Registrar(valida ? ResultadoIntento.Valido : ResultadoIntento.RespuestaNoValida);

                if (valida || ++noValidas >= opciones.IntentosSiNoEsValida)
                {
                    solicitud.AplicarDecision(decision);
                    return;
                }
            }
            catch (ClasificadorNoDisponibleException)
            {
                Registrar(ResultadoIntento.NoDisponible);
                if (++sinRespuesta >= opciones.IntentosSiNoResponde)
                {
                    solicitud.AplicarDecision(new Decision(null, null, MotivoRevision.ClasificadorNoDisponible));
                    return;
                }
                await Task.Delay(opciones.EsperaInicial * Math.Pow(2, sinRespuesta - 1), reloj, cancelacion);
            }

            void Registrar(ResultadoIntento resultado) => solicitud.RegistrarIntento(new IntentoClasificacion(
                clasificador.Modelo, clasificador.VersionInstrucciones(catalogo), inicio, reloj.GetElapsedTime(marca), resultado));
        }
    }
}
