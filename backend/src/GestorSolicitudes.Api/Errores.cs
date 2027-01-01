using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Diagnostics;

namespace GestorSolicitudes.Api;

/// <summary>Convierte los errores previstos del núcleo en respuestas claras. El resto devuelve un 500 sin detalles.</summary>
internal sealed class TraductorDeErrores(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken cancelacion)
    {
        int? codigo = error switch
        {
            DatoNoValidoException => StatusCodes.Status400BadRequest,
            TransicionNoPermitidaException or ConflictoDeEdicionException => StatusCodes.Status409Conflict,
            _ => null
        };
        if (codigo is null) return false;

        contexto.Response.StatusCode = codigo.Value;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = { Status = codigo, Detail = error.Message }
        });
    }
}
