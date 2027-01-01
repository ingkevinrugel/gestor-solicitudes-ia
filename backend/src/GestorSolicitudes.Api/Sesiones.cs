using System.Security.Claims;
using System.Threading.RateLimiting;
using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace GestorSolicitudes.Api;

/// <summary>Primer usuario. Se crea al arrancar solo si no hay ninguno.</summary>
public sealed record UsuarioInicial(string? Cuenta, string? Nombre, string? Clave);

/// <summary>Las personas entran con usuario y contraseña; los programas, como n8n, con la clave de la API.</summary>
public sealed class Sesiones(RepositorioUsuarios usuarios, IPasswordHasher<Usuario> resumidor)
{
    public const string Esquema = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string LimiteDeIntentos = "inicio-de-sesion";
    public const int IntentosPorMinuto = 10;
    public const int LongitudMinimaClave = 12;

    // Se comprueba cuando la cuenta no existe, para que la respuesta tarde lo mismo y no la delate.
    private static readonly string HashDeRelleno = new PasswordHasher<Usuario>().HashPassword(null!, Guid.NewGuid().ToString());

    public async Task<ClaimsPrincipal?> ComprobarAsync(string? cuenta, string? clave, CancellationToken cancelacion)
    {
        var usuario = await usuarios.BuscarAsync(cuenta, cancelacion);
        var resultado = resumidor.VerifyHashedPassword(usuario!, usuario?.HashClave ?? HashDeRelleno, clave ?? "");
        return usuario is null || resultado == PasswordVerificationResult.Failed
            ? null
            : new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, usuario.Nombre)], Esquema));
    }

    /// <param name="claveSencilla">Solo para desarrollo: admite una contraseña corta, como «admin».</param>
    public async Task CrearInicialAsync(UsuarioInicial? inicial, bool claveSencilla, CancellationToken cancelacion = default)
    {
        if (string.IsNullOrWhiteSpace(inicial?.Cuenta)) return;
        var minimo = claveSencilla ? 1 : LongitudMinimaClave;
        if (string.IsNullOrWhiteSpace(inicial.Nombre) || (inicial.Clave?.Length ?? 0) < minimo)
            throw new InvalidOperationException(
                $"«UsuarioInicial» necesita un nombre y una contraseña de al menos {minimo} caracteres.");
        if (await usuarios.HayAlgunoAsync(cancelacion)) return;

        var usuario = new Usuario { Cuenta = RepositorioUsuarios.Normalizar(inicial.Cuenta), Nombre = inicial.Nombre.Trim() };
        usuario.HashClave = resumidor.HashPassword(usuario, inicial.Clave!);
        await usuarios.AgregarAsync(usuario, cancelacion);
    }

    /// <summary>Quién hace el cambio. En una sesión es siempre quien la inició, diga lo que diga la petición.</summary>
    public static string Persona(ClaimsPrincipal usuario, string? indicada) =>
        usuario.Identity is { AuthenticationType: Esquema, Name: { } nombre } ? nombre : indicada ?? "";
}

internal static class RegistroDeSesiones
{
    public static void AgregarSesiones(this IServiceCollection servicios, string claveApi, bool soloHttps)
    {
        const string esquemaMixto = "Mixto";
        servicios.AddScoped<RepositorioUsuarios>();
        servicios.AddScoped<Sesiones>();
        servicios.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
        servicios.AddAuthentication(esquemaMixto)
            .AddPolicyScheme(esquemaMixto, null, opciones => opciones.ForwardDefaultSelector = contexto =>
                contexto.Request.Headers.ContainsKey(AutenticacionPorClave.Cabecera) ? AutenticacionPorClave.Esquema : Sesiones.Esquema)
            .AddScheme<OpcionesClave, AutenticacionPorClave>(AutenticacionPorClave.Esquema, opciones => opciones.Clave = claveApi)
            .AddCookie(Sesiones.Esquema, opciones =>
            {
                opciones.Cookie.Name = "gestor.sesion";
                opciones.Cookie.HttpOnly = true;
                // El navegador no la envía en peticiones que nacen en otra web.
                opciones.Cookie.SameSite = SameSiteMode.Strict;
                opciones.Cookie.SecurePolicy = soloHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
                opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
                // Es una API: responde con un código, no con una redirección.
                opciones.Events.OnRedirectToLogin = contexto => Responder(contexto, StatusCodes.Status401Unauthorized);
                opciones.Events.OnRedirectToAccessDenied = contexto => Responder(contexto, StatusCodes.Status403Forbidden);
            });
        servicios.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy(Sesiones.LimiteDeIntentos, contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = Sesiones.IntentosPorMinuto, Window = TimeSpan.FromMinutes(1) }));
        });

        static Task Responder(RedirectContext<CookieAuthenticationOptions> contexto, int codigo)
        {
            contexto.Response.StatusCode = codigo;
            return Task.CompletedTask;
        }
    }
}
