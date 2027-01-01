using GestorSolicitudes.Infraestructura;
using Microsoft.AspNetCore.Mvc;

namespace GestorSolicitudes.Api.Controladores;

[ApiController]
[Route("api")]
public sealed class GestionController(RepositorioCatalogo catalogos, Consultas consultas, TimeProvider reloj, TimeZoneInfo zona)
    : ControllerBase
{
    [HttpGet("catalogo")]
    public async Task<DatosCatalogo> VerCatalogo(CancellationToken cancelacion) =>
        DatosCatalogo.Desde(await catalogos.CargarAsync(cancelacion));

    /// <summary>Sustituye las categorías, urgencias y expresiones de revisión.</summary>
    [HttpPut("catalogo")]
    public async Task<DatosCatalogo> CambiarCatalogo(DatosCatalogo datos, CancellationToken cancelacion)
    {
        var catalogo = datos.ACatalogo();
        await catalogos.ReemplazarAsync(catalogo, cancelacion);
        return DatosCatalogo.Desde(catalogo);
    }

    /// <summary>Informe de lunes a domingo. Sin fecha, devuelve el de la semana pasada.</summary>
    [HttpGet("informes/semanal")]
    public Task<InformeSemanal> Informe(DateOnly? dia, CancellationToken cancelacion)
    {
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime);
        return consultas.InformeAsync(dia ?? hoy.AddDays(-7), zona, cancelacion);
    }
}
