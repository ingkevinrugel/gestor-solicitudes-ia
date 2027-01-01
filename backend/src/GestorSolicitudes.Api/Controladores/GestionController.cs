using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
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

    /// <summary>Sustituye el catálogo entero. Lo que no se envíe queda vacío, incluida la guía para la IA. Con «version», se rechaza si otra persona lo cambió antes.</summary>
    [HttpPut("catalogo")]
    public async Task<DatosCatalogo> CambiarCatalogo(DatosCatalogo datos, CancellationToken cancelacion)
    {
        var catalogo = datos.ACatalogo();
        await catalogos.ReemplazarAsync(catalogo, datos.Version, cancelacion);
        return DatosCatalogo.Desde(catalogo);
    }

    /// <summary>Añade una respuesta a las que la IA puede enviar sola.</summary>
    [HttpPost("catalogo/respuestas")]
    public async Task<DatosCatalogo> Ensenar(RespuestaPreparada nueva, CancellationToken cancelacion)
    {
        await catalogos.AgregarAsync(nueva, cancelacion: cancelacion);
        return await VerCatalogo(cancelacion);
    }

    /// <summary>Informe de lunes a domingo de la semana que contiene ese día. Sin fecha, el de la semana pasada; con «actual», el de esta.</summary>
    [HttpGet("informes/semanal")]
    public Task<InformeSemanal> Informe(DateOnly? dia, bool actual, CancellationToken cancelacion)
    {
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime);
        return consultas.InformeAsync(dia ?? (actual ? hoy : hoy.AddDays(-7)), zona, cancelacion);
    }
}
