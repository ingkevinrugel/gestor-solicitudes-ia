using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Mvc;

namespace GestorSolicitudes.Api.Controladores;

/// <summary>Quien envía los correos al cliente los pide aquí y los marca uno a uno cuando han salido.</summary>
[ApiController]
[Route("api/respuestas")]
public sealed class RespuestasController(Consultas consultas, IRepositorioSolicitudes repositorio, TimeProvider reloj) : ControllerBase
{
    /// <summary>Correos a clientes que faltan por enviar, del más antiguo al más reciente.</summary>
    [HttpGet]
    public Task<IReadOnlyList<RespuestaPendiente>> Pendientes(int limite = 50, CancellationToken cancelacion = default) =>
        consultas.RespuestasPendientesAsync(limite, cancelacion);

    [HttpPost("{id:long}/enviada")]
    public async Task<IActionResult> Enviada(long id, CancellationToken cancelacion)
    {
        if (await repositorio.BuscarPorMensajeAsync(id, cancelacion) is not { } solicitud)
            return NotFound();
        solicitud.MarcarEnviado(id, reloj.GetUtcNow());
        await repositorio.GuardarAsync(cancelacion);
        return NoContent();
    }
}
