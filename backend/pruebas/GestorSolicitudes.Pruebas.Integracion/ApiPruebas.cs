using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestorSolicitudes.Nucleo;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace GestorSolicitudes.Pruebas.Integracion;

public sealed class ApiPruebas(BaseDePruebas bd) : IClassFixture<BaseDePruebas>, IDisposable
{
    private const string Clave = "clave-de-pruebas";
    private const string ClaveDeMarta = "contraseña-de-pruebas";
    private static int _contador;

    private readonly WebApplicationFactory<Program> _api = Crear(bd);

    private static WebApplicationFactory<Program> Crear(BaseDePruebas bd, IClasificador? ia = null, string? ollama = null, IElector? elector = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Pruebas");
            web.UseSetting("ConnectionStrings:Gestor", bd.Conexion);
            web.UseSetting("Seguridad:Clave", Clave);
            web.UseSetting("Clasificacion:EsperaInicial", "00:00:00");
            web.UseSetting("UsuarioInicial:Cuenta", "Marta");
            web.UseSetting("UsuarioInicial:Nombre", "Marta Ruiz");
            web.UseSetting("UsuarioInicial:Clave", ClaveDeMarta);
            web.UseSetting("Ollama:Modelo", ollama is null ? "" : "prueba");
            web.UseSetting("Ollama:Url", ollama ?? "http://localhost:1/");
            web.ConfigureTestServices(servicios =>
            {
                if (ia is not null) servicios.AddSingleton(ia);
                if (elector is not null) servicios.AddSingleton(elector);
            });
        });

    private static HttpClient Cliente(WebApplicationFactory<Program> api, string clave = Clave)
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Api-Key", clave);
        return cliente;
    }

    private static object Nueva(string? id = null, string mensaje = "Mi pedido no ha llegado") =>
        new { canal = "api", idExterno = id ?? $"n{Interlocked.Increment(ref _contador)}", contacto = "ana@ejemplo.test", mensaje };

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.True(esperado == respuesta.StatusCode, $"{respuesta.StatusCode}: {texto}");
        return JsonDocument.Parse(texto).RootElement;
    }

    private static async Task<string> Guardar(HttpClient cliente, object? datos = null) =>
        (await Leer(await cliente.PostAsJsonAsync("/api/solicitudes", datos ?? Nueva()), HttpStatusCode.Created)).GetProperty("id").GetString()!;

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Sin_la_clave_correcta_no_se_accede()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync("/api/solicitudes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Cliente(_api, "otra").GetAsync("/api/catalogo")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.CreateClient().GetAsync("/salud")).StatusCode);
    }

    [Fact]
    public async Task Con_sesion_el_cambio_queda_a_nombre_de_quien_la_inicio()
    {
        var ruta = $"/api/solicitudes/{await Guardar(Cliente(_api))}/clasificacion";
        var navegador = _api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await navegador.GetAsync("/api/sesion")).StatusCode);

        var inicio = await navegador.PostAsJsonAsync("/api/sesion", new { cuenta = " MARTA ", clave = ClaveDeMarta });
        Assert.Equal("Marta Ruiz", (await Leer(inicio)).GetProperty("nombre").GetString());
        var cookie = Assert.Single(inicio.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);

        var cambio = await Leer(await navegador.PutAsJsonAsync(ruta, new { categoria = "retraso", urgencia = "alta", persona = "Otra" }));
        Assert.Equal("Marta Ruiz", cambio.GetProperty("cambios")[0].GetProperty("persona").GetString());

        await navegador.DeleteAsync("/api/sesion");
        Assert.Equal(HttpStatusCode.Unauthorized, (await navegador.GetAsync("/api/solicitudes")).StatusCode);
    }

    [Fact]
    public async Task Las_credenciales_incorrectas_se_rechazan_y_los_intentos_se_limitan()
    {
        await using var api = Crear(bd);
        var navegador = api.CreateClient();
        Task<HttpResponseMessage> Probar(string cuenta) => navegador.PostAsJsonAsync("/api/sesion", new { cuenta, clave = "no es esta" });

        var conocida = await Leer(await Probar("marta"), HttpStatusCode.Unauthorized);
        var desconocida = await Leer(await Probar("nadie"), HttpStatusCode.Unauthorized);
        Assert.Equal(conocida.GetProperty("detail").GetString(), desconocida.GetProperty("detail").GetString());

        for (var i = 2; i < Api.Sesiones.IntentosPorMinuto; i++) await Probar("marta");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Probar("marta")).StatusCode);
    }

    [Fact]
    public async Task Fuera_de_desarrollo_no_arranca_con_una_contraseña_corta()
    {
        await using var api = Crear(bd).WithWebHostBuilder(web => web.UseSetting("UsuarioInicial:Clave", "admin"));
        Assert.Contains("al menos 12", Assert.Throws<InvalidOperationException>(() => api.CreateClient()).Message);
    }

    [Fact]
    public async Task Los_totales_incluyen_todos_los_estados()
    {
        var cliente = Cliente(_api);
        await Guardar(cliente);
        var totales = await Leer(await cliente.GetAsync("/api/solicitudes/totales"));
        Assert.Equal(Enum.GetNames<EstadoSolicitud>().Order(), totales.EnumerateObject().Select(t => t.Name).Order());
        Assert.True(totales.GetProperty("Recibida").GetInt32() > 0);
    }

    [Fact]
    public async Task Repetir_un_envio_devuelve_la_misma_solicitud()
    {
        var cliente = Cliente(_api);
        var id = await Guardar(cliente, Nueva("repetido"));
        var segunda = await Leer(await cliente.PostAsJsonAsync("/api/solicitudes", Nueva("repetido")));
        Assert.Equal(id, segunda.GetProperty("id").GetString());
    }

    [Fact]
    public async Task Los_datos_incorrectos_explican_el_motivo()
    {
        var error = await Leer(await Cliente(_api).PostAsJsonAsync("/api/solicitudes", new { canal = "api", idExterno = "x" }), HttpStatusCode.BadRequest);
        Assert.Equal("Falta el contacto. Falta el mensaje.", error.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Sin_IA_una_persona_puede_completar_todo_el_recorrido()
    {
        var cliente = Cliente(_api);
        var ruta = $"/api/solicitudes/{await Guardar(cliente)}";

        var revision = await Leer(await cliente.PostAsync($"{ruta}/clasificar", null));
        Assert.Equal("EnRevision", revision.GetProperty("estado").GetString());
        Assert.Equal("ClasificadorNoDisponible", revision.GetProperty("motivoRevision").GetString());
        Assert.Equal(3, revision.GetProperty("intentos").GetArrayLength());
        await Leer(await cliente.PostAsync($"{ruta}/asignar", null), HttpStatusCode.Conflict);

        var mala = new { categoria = "inventada", urgencia = "alta", persona = "Marta" };
        await Leer(await cliente.PutAsJsonAsync($"{ruta}/clasificacion", mala), HttpStatusCode.BadRequest);
        await Leer(await cliente.PutAsJsonAsync($"{ruta}/clasificacion", new { categoria = "retraso", urgencia = "alta", persona = "Marta" }));
        await Leer(await cliente.PostAsync($"{ruta}/asignar", null));
        await Leer(await cliente.PostAsync($"{ruta}/cerrar", null));

        var final = await Leer(await cliente.GetAsync(ruta));
        Assert.Equal("Cerrada", final.GetProperty("estado").GetString());
        Assert.Equal("logistica", final.GetProperty("responsable").GetString());
        Assert.Equal("Marta", final.GetProperty("cambios")[0].GetProperty("persona").GetString());
    }

    private sealed class IaFija(Propuesta propuesta, int milisegundos = 0) : IClasificador
    {
        public int Llamadas;
        public string Modelo => "fija";
        public string VersionInstrucciones(Catalogo catalogo) => "1";
        public async Task<Propuesta> ClasificarAsync(string mensaje, Catalogo catalogo, CancellationToken cancelacion)
        {
            Interlocked.Increment(ref Llamadas);
            await Task.Delay(milisegundos, cancelacion);
            return propuesta;
        }
    }

    [Fact]
    public async Task Con_IA_acepta_lo_claro_y_revisa_lo_delicado()
    {
        await using var api = Crear(bd, new IaFija(new("factura", "media", false)));
        var cliente = Cliente(api);
        async Task<string?> Estado(string mensaje) =>
            (await Leer(await cliente.PostAsync($"/api/solicitudes/{await Guardar(cliente, Nueva(mensaje: mensaje))}/clasificar", null)))
                .GetProperty("estado").GetString();

        Assert.Equal("Clasificada", await Estado("No encuentro la factura de octubre"));
        Assert.Equal("EnRevision", await Estado("Lo pasaré a mi abogado"));
    }

    [Fact]
    public async Task Con_un_modelo_configurado_la_API_lo_usa_y_lo_registra()
    {
        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseUrls("http://127.0.0.1:0");
        await using var ollama = constructor.Build();
        ollama.MapPost("/api/chat", () => new { message = new { content = """{"categoria":"retraso","urgencia":"media","ambigua":false,"delicada":false}""" } });
        await ollama.StartAsync();

        await using var api = Crear(bd, ollama: ollama.Urls.Single() + "/");
        var cliente = Cliente(api);
        var solicitud = await Leer(await cliente.PostAsync($"/api/solicitudes/{await Guardar(cliente)}/clasificar", null));
        Assert.Equal("Clasificada", solicitud.GetProperty("estado").GetString());
        Assert.Equal("retraso", solicitud.GetProperty("categoria").GetString());
        Assert.Equal("prueba", solicitud.GetProperty("intentos")[0].GetProperty("modelo").GetString());
        Assert.Equal(12, solicitud.GetProperty("intentos")[0].GetProperty("versionInstrucciones").GetString()!.Length);
    }

    [Fact]
    public async Task Procesar_dos_veces_asigna_una_vez_y_deja_un_solo_aviso()
    {
        await using var api = Crear(bd, new IaFija(new("factura", "media", false)));
        var cliente = Cliente(api);
        var id = await Guardar(cliente, Nueva(mensaje: "Necesito la factura de mayo"));
        async Task<JsonElement[]> Avisos() => [.. (await Leer(await cliente.GetAsync("/api/avisos?limite=200")))
            .EnumerateArray().Where(a => a.GetProperty("id").GetString() == id)];

        Assert.Empty(await Avisos());
        await Leer(await cliente.PostAsync($"/api/solicitudes/{id}/procesar", null));
        var segunda = await Leer(await cliente.PostAsync($"/api/solicitudes/{id}/procesar", null));
        Assert.Equal("Asignada", segunda.GetProperty("estado").GetString());
        Assert.Equal(1, segunda.GetProperty("intentos").GetArrayLength());
        Assert.Equal("administracion", Assert.Single(await Avisos()).GetProperty("responsable").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsJsonAsync($"/api/avisos/{id}/enviado", new { estado = "EnRevision" })).StatusCode);
        Assert.Single(await Avisos());
        await cliente.PostAsJsonAsync($"/api/avisos/{id}/enviado", new { estado = "Asignada" });
        Assert.Empty(await Avisos());
    }

    private sealed class ElectorFijo(string? codigo) : IElector
    {
        public Task<string?> ElegirAsync(string mensaje, IReadOnlyList<Opcion> opciones, CancellationToken cancelacion) =>
            Task.FromResult(opciones.Any(o => o.Codigo == codigo) ? codigo : null);

        public Task<RespuestaAnterior?> ElegirParecidaAsync(
            string mensaje, IReadOnlyList<RespuestaAnterior> anteriores, CancellationToken cancelacion) =>
            Task.FromResult(anteriores.FirstOrDefault(a => a.Pregunta == mensaje));
    }

    private static async Task<JsonElement[]> Correos(HttpClient cliente, string correo) =>
        [.. (await Leer(await cliente.GetAsync("/api/respuestas?limite=200"))).EnumerateArray().Where(r => r.GetProperty("correo").GetString() == correo)];

    [Fact]
    public async Task Con_un_dato_el_cliente_recibe_una_sola_respuesta_y_nadie_un_aviso()
    {
        await using var api = Crear(bd, new IaFija(new("otra", "media", false)), elector: new ElectorFijo("horario"));
        var cliente = Cliente(api);
        var id = await Guardar(cliente, new { canal = "api", idExterno = "horario", contacto = "horario@ejemplo.test", mensaje = "¿A qué hora abrís?" });

        await Leer(await cliente.PostAsync($"/api/solicitudes/{id}/procesar", null));
        var solicitud = await Leer(await cliente.PostAsync($"/api/solicitudes/{id}/procesar", null));
        Assert.Equal("Cerrada", solicitud.GetProperty("estado").GetString());
        Assert.DoesNotContain((await Leer(await cliente.GetAsync("/api/avisos?limite=200"))).EnumerateArray(), a => a.GetProperty("id").GetString() == id);

        var correo = Assert.Single(await Correos(cliente, "horario@ejemplo.test"));
        Assert.Equal("Automatica", correo.GetProperty("tipo").GetString());
        Assert.Contains("de 9:00 a 18:00", correo.GetProperty("texto").GetString());

        var enviada = $"/api/respuestas/{correo.GetProperty("id").GetInt64()}/enviada";
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync(enviada, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync(enviada, null)).StatusCode);
        Assert.Empty(await Correos(cliente, "horario@ejemplo.test"));
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.PostAsync("/api/respuestas/999999/enviada", null)).StatusCode);
    }

    [Fact]
    public async Task Sin_dato_avisa_de_la_espera_y_despues_contesta_la_persona_de_la_sesion()
    {
        await using var api = Crear(bd, new IaFija(new("factura", "media", false)), elector: new ElectorFijo(null));
        var navegador = api.CreateClient();
        await Leer(await navegador.PostAsJsonAsync("/api/sesion", new { cuenta = "marta", clave = ClaveDeMarta }));
        var ruta = $"/api/solicitudes/{await Guardar(navegador, new { canal = "api", idExterno = "espera", contacto = "espera@ejemplo.test", mensaje = "Falta una factura" })}";

        var asignada = await Leer(await navegador.PostAsync($"{ruta}/procesar", null));
        Assert.Equal("Asignada", asignada.GetProperty("estado").GetString());
        Assert.True(asignada.GetProperty("admiteRespuesta").GetBoolean());
        Assert.Equal("Espera", Assert.Single(await Correos(navegador, "espera@ejemplo.test")).GetProperty("tipo").GetString());

        await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = " " }), HttpStatusCode.BadRequest);
        var cerrada = await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = "Te la envío hoy.", persona = "Otra" }));
        Assert.Equal("Cerrada", cerrada.GetProperty("estado").GetString());
        var ultimo = cerrada.GetProperty("mensajes")[1];
        Assert.Equal("Marta Ruiz", ultimo.GetProperty("autor").GetString());
        Assert.Equal(["Espera", "Persona"], (await Correos(navegador, "espera@ejemplo.test")).Select(c => c.GetProperty("tipo").GetString()));
        await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = "Otra vez" }), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task La_siguiente_pregunta_parecida_llega_con_la_ultima_respuesta_de_una_persona()
    {
        await using var api = Crear(bd, new IaFija(new("otra", "media", false)), elector: new ElectorFijo(null));
        var cliente = Cliente(api);
        async Task<JsonElement> Atender(string quien, string? texto)
        {
            var ruta = $"/api/solicitudes/{await Guardar(cliente, new { canal = "api", idExterno = quien, contacto = $"{quien}@ejemplo.test", mensaje = "¿Cuánto mide el cable?" })}";
            var solicitud = await Leer(await cliente.PostAsync($"{ruta}/procesar", null));
            if (texto is not null) await Leer(await cliente.PostAsJsonAsync($"{ruta}/responder", new { texto, persona = "Marta" }));
            return solicitud;
        }

        Assert.Equal(JsonValueKind.Null, (await Atender("cable1", "Dos metros.")).GetProperty("sugerencia").ValueKind);
        Assert.Equal("Dos metros.", (await Atender("cable2", "Perdona, un metro.")).GetProperty("sugerencia").GetString());
        var tercera = await Atender("cable3", null);
        Assert.Equal("Perdona, un metro.", tercera.GetProperty("sugerencia").GetString());
        Assert.Equal("Asignada", tercera.GetProperty("estado").GetString());
        Assert.Equal("Espera", Assert.Single(await Correos(cliente, "cable3@ejemplo.test")).GetProperty("tipo").GetString());
    }

    [Fact]
    public async Task Lo_que_contesta_una_persona_se_puede_usar_despues_con_otros()
    {
        await using var api = Crear(bd, new IaFija(new("stock", "media", false)), elector: new ElectorFijo("descuento por cantidad"));
        var cliente = Cliente(api);
        async Task<string> Procesada(string quien)
        {
            var ruta = $"/api/solicitudes/{await Guardar(cliente, new { canal = "api", idExterno = quien, contacto = $"{quien}@ejemplo.test", mensaje = "¿Y si compro mucho?" })}";
            await Leer(await cliente.PostAsync($"{ruta}/procesar", null));
            return ruta;
        }
        async Task<string?> Estado(string ruta) => (await Leer(await cliente.GetAsync(ruta))).GetProperty("estado").GetString();
        object Con(string codigo) => new { texto = "Ana, un 10 %.", persona = "Marta", guardar = new { codigo, cuando = "pregunta por cantidad", texto = "Hacemos un 10 %." } };

        var primera = await Procesada("aprende1");
        await Leer(await cliente.PostAsJsonAsync($"{primera}/responder", Con("horario")), HttpStatusCode.BadRequest); // Ese nombre ya existe.
        Assert.Equal("Asignada", await Estado(primera));

        await Leer(await cliente.PostAsJsonAsync($"{primera}/responder", Con("descuento por cantidad")));
        Assert.Equal("Cerrada", await Estado(await Procesada("aprende2")));
        var recibido = Assert.Single(await Correos(cliente, "aprende2@ejemplo.test")).GetProperty("texto").GetString();
        Assert.Contains("Hacemos un 10 %.", recibido);
        Assert.DoesNotContain("Ana", recibido);
    }

    [Fact]
    public async Task En_revision_se_contesta_confirmando_la_clasificacion_y_se_ensena_despues()
    {
        await using var api = Crear(bd, new IaFija(new("stock", "media", true)), elector: new ElectorFijo(null));
        var navegador = api.CreateClient();
        await Leer(await navegador.PostAsJsonAsync("/api/sesion", new { cuenta = "marta", clave = ClaveDeMarta }));
        var ruta = $"/api/solicitudes/{await Guardar(navegador, new { canal = "api", idExterno = "directa", contacto = "directa@ejemplo.test", mensaje = "Un amigo me habló de un 10 %" })}";
        Assert.Equal("EnRevision", (await Leer(await navegador.PostAsync($"{ruta}/procesar", null))).GetProperty("estado").GetString());

        await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = "Sí." }), HttpStatusCode.Conflict); // Falta confirmar.
        await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = " ", categoria = "stock", urgencia = "media" }), HttpStatusCode.BadRequest);
        var intacta = await Leer(await navegador.GetAsync(ruta));
        Assert.Equal(("EnRevision", 0), (intacta.GetProperty("estado").GetString(), intacta.GetProperty("cambios").GetArrayLength()));

        var cerrada = await Leer(await navegador.PostAsJsonAsync($"{ruta}/responder", new { texto = "Sí.", categoria = "stock", urgencia = "media" }));
        Assert.Equal("Cerrada", cerrada.GetProperty("estado").GetString());
        Assert.Equal("Marta Ruiz", Assert.Single(cerrada.GetProperty("cambios").EnumerateArray()).GetProperty("persona").GetString());
        Assert.Equal(["Espera", "Persona"], (await Correos(navegador, "directa@ejemplo.test")).Select(c => c.GetProperty("tipo").GetString()));

        var nueva = new { codigo = "oferta de un amigo", cuando = "pregunta por la oferta de un conocido", texto = "Sí, un 10 %." };
        var catalogo = await Leer(await navegador.PostAsJsonAsync("/api/catalogo/respuestas", nueva));
        Assert.Equal("Sí, un 10 %.", catalogo.GetProperty("respuestas").EnumerateArray().Last().GetProperty("texto").GetString());
        await Leer(await navegador.PostAsJsonAsync("/api/catalogo/respuestas", nueva), HttpStatusCode.BadRequest); // Ese nombre ya existe.
    }

    [Fact]
    public async Task Procesar_a_la_vez_llama_a_la_IA_una_sola_vez()
    {
        var ia = new IaFija(new("factura", "media", false), milisegundos: 300);
        await using var api = Crear(bd, ia);
        var cliente = Cliente(api);
        var id = await Guardar(cliente, Nueva(mensaje: "Necesito la factura de junio"));

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => cliente.PostAsync($"/api/solicitudes/{id}/procesar", null)));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, ia.Llamadas);
    }

    [Fact]
    public async Task Las_paginas_no_repiten_ni_saltan_solicitudes()
    {
        var cliente = Cliente(_api);
        var creadas = new List<string>();
        for (var i = 0; i < 5; i++) creadas.Add(await Guardar(cliente));

        var vistas = new List<string>();
        long? cursor = 0;
        while (cursor is not null)
        {
            var pagina = await Leer(await cliente.GetAsync($"/api/solicitudes?limite=2&despuesDe={cursor}"));
            vistas.AddRange(pagina.GetProperty("solicitudes").EnumerateArray().Select(s => s.GetProperty("id").GetString()!));
            cursor = pagina.GetProperty("siguiente").ValueKind == JsonValueKind.Null ? null : pagina.GetProperty("siguiente").GetInt64();
        }
        Assert.Equal(vistas.Count, vistas.Distinct().Count());
        Assert.Equal(creadas, vistas.Where(creadas.Contains));
    }

    [Fact]
    public async Task Con_las_ultimas_primero_tampoco_se_repite_ni_se_salta_ninguna()
    {
        var cliente = Cliente(_api);
        var creadas = new List<string>();
        for (var i = 0; i < 5; i++) creadas.Add(await Guardar(cliente));

        var vistas = new List<string>();
        for (long? cursor = 0; cursor is not null;)
        {
            var pagina = await Leer(await cliente.GetAsync($"/api/solicitudes?recientes=true&limite=2&despuesDe={cursor}"));
            vistas.AddRange(pagina.GetProperty("solicitudes").EnumerateArray().Select(s => s.GetProperty("id").GetString()!));
            cursor = pagina.GetProperty("siguiente").ValueKind == JsonValueKind.Null ? null : pagina.GetProperty("siguiente").GetInt64();
        }
        Assert.Equal(vistas.Count, vistas.Distinct().Count());
        Assert.Equal(Enumerable.Reverse(creadas), vistas.Take(5));
    }

    [Fact]
    public async Task Una_solicitud_desconocida_devuelve_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Cliente(_api).GetAsync($"/api/solicitudes/{Guid.NewGuid()}")).StatusCode);
}

public class CatalogoPruebas(BaseDePruebas bd) : IClassFixture<BaseDePruebas>
{
    [Fact]
    public async Task Se_cambia_entero_o_no_se_cambia()
    {
        await using var contexto = bd.Abrir();
        var repositorio = new Infraestructura.RepositorioCatalogo(contexto);
        await repositorio.ReemplazarAsync(new([new("b", "x"), new("a", "y", true)], ["alta", "baja"], ["virus"], "guía antigua", [new("vieja", "x", "y")]));
        await repositorio.ReemplazarAsync(new([new("accesos", "sistemas")], ["critica"], guia: "accesos: contraseñas", respuestas: [new("z", "uno", "1"), new("a", "dos", "2")]));

        await using var otro = bd.Abrir();
        var leido = await new Infraestructura.RepositorioCatalogo(otro).CargarAsync();
        Assert.Equal(new Categoria("accesos", "sistemas"), Assert.Single(leido.Categorias));
        Assert.Equal(["critica"], leido.Urgencias);
        Assert.Empty(leido.ExpresionesDeRevision);
        Assert.Equal("accesos: contraseñas", leido.Guia);
        Assert.Equal([new("z", "uno", "1"), new RespuestaPreparada("a", "dos", "2")], leido.Respuestas);
        Assert.Throws<DatoNoValidoException>(() => new Api.DatosCatalogo(null, null, null).ACatalogo());
    }

    [Fact]
    public async Task Si_dos_personas_lo_editan_a_la_vez_solo_se_guarda_el_primer_cambio()
    {
        await using (var contexto = bd.Abrir())
            await new Infraestructura.RepositorioCatalogo(contexto).ReemplazarAsync(new([new("a", "x")], ["alta"]));
        var version = Infraestructura.RepositorioCatalogo.Version(new([new("a", "x")], ["alta"]));

        async Task<bool> Guardar(string responsable)
        {
            await using var contexto = bd.Abrir();
            try { await new Infraestructura.RepositorioCatalogo(contexto).ReemplazarAsync(new([new("a", responsable)], ["alta"]), version); }
            catch (ConflictoDeEdicionException) { return false; }
            return true;
        }

        var guardados = await Task.WhenAll(Guardar("uno"), Guardar("dos"));
        Assert.Single(guardados, g => g);
        await using var final = bd.Abrir();
        Assert.Equal(guardados[0] ? "uno" : "dos", Assert.Single((await new Infraestructura.RepositorioCatalogo(final).CargarAsync()).Categorias).Responsable);
    }
}
