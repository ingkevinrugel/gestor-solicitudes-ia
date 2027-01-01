using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Mvc;

namespace GestorSolicitudes.Api.Controladores;

/// <param name="Estado">El que tenía la solicitud al preparar el aviso, tal como vino en la lista.</param>
public sealed record AvisoEnviado(EstadoSolicitud Estado);

/// <summary>Quien envía los avisos los pide aquí y los marca uno a uno cuando han salido.</summary>
[ApiController]
[Route("api/avisos")]
public sealed class AvisosController(Consultas consultas, IRepositorioSolicitudes repositorio) : ControllerBase
{
    /// <summary>Solicitudes que alguien tiene que atender y de las que aún no se ha avisado.</summary>
    [HttpGet]
    public Task<IReadOnlyList<ResumenSolicitud>> Pendientes(int limite = 50, CancellationToken cancelacion = default) =>
        consultas.AvisosPendientesAsync(limite, cancelacion);

    /// <summary>Si la solicitud cambió después de preparar el aviso, el nuevo sigue pendiente.</summary>
    [HttpPost("{id:guid}/enviado")]
    public async Task<IActionResult> Enviado(Guid id, AvisoEnviado aviso, CancellationToken cancelacion)
    {
        if (await repositorio.BuscarAsync(id, cancelacion) is not { } solicitud)
            return NotFound();
        solicitud.MarcarAvisada(aviso.Estado);
        await repositorio.GuardarAsync(cancelacion);
        return NoContent();
    }
}
