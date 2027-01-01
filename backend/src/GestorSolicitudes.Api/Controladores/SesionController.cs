using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GestorSolicitudes.Api.Controladores;

public sealed record Credenciales(string? Cuenta, string? Clave);

public sealed record SesionActual(string Nombre);

[ApiController]
[Route("api/sesion")]
public sealed class SesionController(Sesiones sesiones) : ControllerBase
{
    [HttpGet]
    public SesionActual Ver() => new(User.Identity!.Name!);

    [HttpPost, AllowAnonymous, EnableRateLimiting(Sesiones.LimiteDeIntentos)]
    public async Task<ActionResult<SesionActual>> Iniciar(Credenciales datos, CancellationToken cancelacion)
    {
        if (await sesiones.ComprobarAsync(datos.Cuenta, datos.Clave, cancelacion) is not { } persona)
            return Problem("El usuario o la contraseña no son correctos.", statusCode: StatusCodes.Status401Unauthorized);
        await HttpContext.SignInAsync(Sesiones.Esquema, persona);
        return new SesionActual(persona.Identity!.Name!);
    }

    [HttpDelete, AllowAnonymous]
    public async Task<IActionResult> Cerrar()
    {
        await HttpContext.SignOutAsync(Sesiones.Esquema);
        return NoContent();
    }
}
