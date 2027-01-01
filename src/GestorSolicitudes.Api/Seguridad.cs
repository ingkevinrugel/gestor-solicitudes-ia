using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace GestorSolicitudes.Api;

public sealed class OpcionesClave : AuthenticationSchemeOptions
{
    public string Clave { get; set; } = "";
}

/// <summary>Acepta las peticiones que traen la clave correcta en la cabecera <c>X-Api-Key</c>.</summary>
public sealed class AutenticacionPorClave(
    IOptionsMonitor<OpcionesClave> opciones, ILoggerFactory registro, UrlEncoder codificador)
    : AuthenticationHandler<OpcionesClave>(opciones, registro, codificador)
{
    public const string Esquema = "Clave";
    public const string Cabecera = "X-Api-Key";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Cabecera, out var recibida))
            return Task.FromResult(AuthenticateResult.NoResult());

        // Comparar en tiempo constante evita deducir la clave midiendo cuánto tarda la respuesta.
        if (!CryptographicOperations.FixedTimeEquals(Resumen(recibida.ToString()), Resumen(Options.Clave)))
            return Task.FromResult(AuthenticateResult.Fail("Clave incorrecta."));

        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Name, "integracion")], Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema)));
    }

    private static byte[] Resumen(string texto) => SHA256.HashData(Encoding.UTF8.GetBytes(texto));
}

/// <summary>Añade el botón «Authorize» a la página de pruebas.</summary>
internal sealed class ClaveEnDocumentacion : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken cancelacion)
    {
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            [AutenticacionPorClave.Esquema] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = AutenticacionPorClave.Cabecera
            }
        };
        documento.Security = [new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(AutenticacionPorClave.Esquema, documento)] = []
        }];
        return Task.CompletedTask;
    }
}
