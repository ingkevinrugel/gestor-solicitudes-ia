using System.Text.Json.Serialization;
using GestorSolicitudes.Api;
using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var configuracion = builder.Configuration;

string Obligatorio(string nombre) => configuracion[nombre] is { Length: > 0 } valor
    ? valor
    : throw new InvalidOperationException($"Falta la configuración «{nombre}». Consulta el README.");

var conexion = Obligatorio("ConnectionStrings:Gestor");
var clave = Obligatorio("Seguridad:Clave");

builder.WebHost.ConfigureKestrel(servidor => servidor.Limits.MaxRequestBodySize = 1_000_000);

builder.Services.AddDbContext<GestorContexto>(opciones => opciones.UseSqlServer(conexion));
builder.Services.AddScoped<IRepositorioSolicitudes, RepositorioSolicitudes>();
builder.Services.AddScoped<RepositorioCatalogo>();
builder.Services.AddScoped<Consultas>();
builder.Services.AddScoped<ServicioRecepcion>();
builder.Services.AddScoped<ServicioClasificacion>();
var ollama = configuracion.GetSection("Ollama").Get<OpcionesOllama>() ?? new();
if (ollama.Modelo.Length == 0)
    builder.Services.AddSingleton<IClasificador, SinClasificador>();
else
    builder.Services.AddSingleton(ollama).AddHttpClient<IClasificador, ClasificadorOllama>(http =>
    {
        http.BaseAddress = ollama.Url;
        http.Timeout = ollama.EsperaMaxima;
    });
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(TimeZoneInfo.FindSystemTimeZoneById(Obligatorio("ZonaHoraria")));
builder.Services.AddSingleton(configuracion.GetSection("Clasificacion").Get<OpcionesClasificacion>() ?? new());

builder.Services.AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TraductorDeErrores>();
builder.Services.AddHealthChecks().AddCheck<SaludBaseDeDatos>("base-de-datos");
builder.Services.AddOpenApi(documento => documento.AddDocumentTransformer<ClaveEnDocumentacion>());

builder.Services.AgregarSesiones(clave, soloHttps: builder.Environment.IsProduction());
// Todo exige una sesión o la clave, salvo lo que se marque como público.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
    app.UseSwaggerUI(pagina => pagina.SwaggerEndpoint("/openapi/v1.json", "Gestor de solicitudes"));
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous();
app.MapHealthChecks("/salud").AllowAnonymous();
app.MapControllers();

await using (var ambito = app.Services.CreateAsyncScope())
{
    if (app.Environment.IsDevelopment())
        await ambito.ServiceProvider.GetRequiredService<GestorContexto>().Database.MigrateAsync();

    var catalogos = ambito.ServiceProvider.GetRequiredService<RepositorioCatalogo>();
    if (!await catalogos.ExisteAsync())
    {
        var inicial = configuracion.GetSection("CatalogoInicial").Get<DatosCatalogo>()
            ?? throw new InvalidOperationException("Falta la configuración «CatalogoInicial».");
        await catalogos.ReemplazarAsync(inicial.ACatalogo());
    }

    await ambito.ServiceProvider.GetRequiredService<Sesiones>()
        .CrearInicialAsync(configuracion.GetSection("UsuarioInicial").Get<UsuarioInicial>(), claveSencilla: app.Environment.IsDevelopment());
}

await app.RunAsync();
