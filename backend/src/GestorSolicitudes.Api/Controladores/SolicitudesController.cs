using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Mvc;

namespace GestorSolicitudes.Api.Controladores;

[ApiController]
[Route("api/solicitudes")]
public sealed class SolicitudesController(
    IRepositorioSolicitudes repositorio, RepositorioCatalogo catalogos, TimeProvider reloj) : ControllerBase
{
    /// <summary>El modelo local atiende una solicitud cada vez; en paralelo solo sumarían esperas.</summary>
    private static readonly SemaphoreSlim TurnoDeProcesar = new(1);

    /// <summary>Guarda una solicitud. Repetir el mismo envío devuelve la que ya existía.</summary>
    [HttpPost]
    public async Task<ActionResult<DetalleSolicitud>> Recibir(
        NuevaSolicitud datos, [FromServices] ServicioRecepcion recepcion, CancellationToken cancelacion)
    {
        var resultado = await recepcion.RecibirAsync(datos.Canal, datos.IdExterno, datos.Contacto, datos.Mensaje, cancelacion);
        if (resultado.Solicitud is null)
            return Problem(string.Join(" ", resultado.Errores), statusCode: StatusCodes.Status400BadRequest);

        var detalle = DetalleSolicitud.Desde(resultado.Solicitud);
        return resultado.YaExistia ? Ok(detalle) : CreatedAtAction(nameof(Ver), new { id = detalle.Id }, detalle);
    }

    /// <summary>Lista por orden de llegada, o con las últimas primero si se pide «recientes». Para la página siguiente, envía «siguiente» en «despuesDe».</summary>
    [HttpGet]
    public Task<Pagina> Listar(
        [FromServices] Consultas consultas, EstadoSolicitud? estado, long despuesDe = 0, int limite = 50, bool recientes = false,
        CancellationToken cancelacion = default) =>
        consultas.ListarAsync(estado, despuesDe, limite, recientes, cancelacion);

    /// <summary>Cuántas solicitudes hay en cada estado.</summary>
    [HttpGet("totales")]
    public Task<IReadOnlyDictionary<EstadoSolicitud, int>> Totales([FromServices] Consultas consultas, CancellationToken cancelacion) =>
        consultas.TotalesAsync(cancelacion);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DetalleSolicitud>> Ver(Guid id, CancellationToken cancelacion) =>
        await repositorio.BuscarAsync(id, cancelacion) is { } solicitud ? DetalleSolicitud.Desde(solicitud) : NotFound();

    /// <summary>Solo clasifica, sin contestar al cliente. Si la IA falla o duda, queda en revisión.</summary>
    [HttpPost("{id:guid}/clasificar")]
    public Task<ActionResult<DetalleSolicitud>> Clasificar(
        Guid id, [FromServices] ServicioClasificacion servicio, CancellationToken cancelacion) =>
        CambiarAsync(id, (solicitud, catalogo) => servicio.ClasificarAsync(solicitud, catalogo, cancelacion), cancelacion);

    /// <summary>
    /// Clasifica y contesta al cliente si hay un dato para hacerlo. Si no, la asigna o la deja en revisión, y avisa al cliente de la espera.
    /// Lo usan la automatización y la pantalla: si ya estaba procesada, no cambia nada.
    /// </summary>
    [HttpPost("{id:guid}/procesar")]
    public async Task<ActionResult<DetalleSolicitud>> Procesar(
        Guid id, [FromServices] ServicioClasificacion servicio, [FromServices] ServicioRespuestas respuestas, CancellationToken cancelacion)
    {
        await TurnoDeProcesar.WaitAsync(cancelacion);
        try
        {
            return await CambiarAsync(id, async (solicitud, catalogo) =>
            {
                if (solicitud.Estado != EstadoSolicitud.Recibida) return;
                await servicio.ClasificarAsync(solicitud, catalogo, cancelacion);
                await respuestas.ResolverAsync(solicitud, catalogo, cancelacion);
            }, cancelacion);
        }
        finally
        {
            TurnoDeProcesar.Release();
        }
    }

    /// <summary>Una persona decide la clasificación. Se conserva el valor anterior.</summary>
    [HttpPut("{id:guid}/clasificacion")]
    public Task<ActionResult<DetalleSolicitud>> Corregir(Guid id, Correccion datos, CancellationToken cancelacion) =>
        CambiarAsync(id, (solicitud, catalogo) =>
        {
            solicitud.Corregir(datos.Categoria ?? "", datos.Urgencia ?? "", Sesiones.Persona(User, datos.Persona), catalogo, reloj.GetUtcNow());
            return Task.CompletedTask;
        }, cancelacion);

    /// <summary>Asigna la solicitud al responsable de su categoría. Si el cliente no ha recibido nada, le avisa de la espera.</summary>
    [HttpPost("{id:guid}/asignar")]
    public Task<ActionResult<DetalleSolicitud>> Asignar(
        Guid id, [FromServices] ServicioRespuestas respuestas, CancellationToken cancelacion) =>
        CambiarAsync(id, (solicitud, catalogo) => { respuestas.Asignar(solicitud, catalogo); return Task.CompletedTask; }, cancelacion);

    /// <summary>Una persona contesta al cliente por correo, y puede confirmar la clasificación a la vez. Con eso, la solicitud queda cerrada.</summary>
    [HttpPost("{id:guid}/responder")]
    public Task<ActionResult<DetalleSolicitud>> Responder(Guid id, Respuesta datos, CancellationToken cancelacion) =>
        CambiarAsync(id, async (solicitud, catalogo) =>
        {
            var (persona, ahora) = (Sesiones.Persona(User, datos.Persona), reloj.GetUtcNow());
            if (datos.Categoria is not null || datos.Urgencia is not null)
                solicitud.Corregir(datos.Categoria ?? "", datos.Urgencia ?? "", persona, catalogo, ahora);
            if (solicitud.Estado == EstadoSolicitud.Clasificada)
                solicitud.Asignar(catalogo);
            solicitud.Responder(datos.Texto, persona, ahora);
            if (datos.Guardar is { } nueva)
                await catalogos.AgregarAsync(nueva, () => repositorio.GuardarAsync(cancelacion), cancelacion);
        }, cancelacion);

    [HttpPost("{id:guid}/cerrar")]
    public Task<ActionResult<DetalleSolicitud>> Cerrar(Guid id, CancellationToken cancelacion) =>
        CambiarAsync(id, (solicitud, _) => { solicitud.Cerrar(); return Task.CompletedTask; }, cancelacion);

    private async Task<ActionResult<DetalleSolicitud>> CambiarAsync(
        Guid id, Func<Solicitud, Catalogo, Task> cambio, CancellationToken cancelacion)
    {
        if (await repositorio.BuscarAsync(id, cancelacion) is not { } solicitud)
            return NotFound();
        await cambio(solicitud, await catalogos.CargarAsync(cancelacion));
        await repositorio.GuardarAsync(cancelacion);
        return DetalleSolicitud.Desde(solicitud);
    }
}
