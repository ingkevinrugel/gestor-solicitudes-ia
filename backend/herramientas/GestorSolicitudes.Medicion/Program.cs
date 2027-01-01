// Compara un modelo con las respuestas esperadas, usando el código y la configuración reales.
// Uso, desde la raíz: dotnet run --project backend/herramientas/GestorSolicitudes.Medicion -- <ajuste|medicion> <modelo> [respuestas|aprendida|sugerencias]
// Con «respuestas» no mide la clasificación, sino qué respuesta elige para el cliente.
// Con «aprendida» añade una respuesta que guardó una persona. Con «sugerencias» busca una contestada antes, para el empleado.
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.VisualBasic.FileIO;

Console.OutputEncoding = Encoding.UTF8;
if (args is not [("ajuste" or "medicion") and var uso, var modelo, .. var resto]
    || resto is not ([] or ["respuestas" or "aprendida" or "sugerencias"]))
{
    Console.Error.WriteLine("Uso: <ajuste|medicion> <modelo> [respuestas|aprendida|sugerencias]");
    return 1;
}

const string Ajustes = "backend/src/GestorSolicitudes.Api/appsettings";
var catalogo = LeerCatalogo($"{Ajustes}.json");
var opciones = new OpcionesOllama { Modelo = modelo };
using var http = new HttpClient { BaseAddress = opciones.Url, Timeout = opciones.EsperaMaxima };
if (resto is [var prueba]) return await MedirRespuestasAsync(prueba);

var casos = Leer("datos/solicitudes-prueba.csv").Where(c => c["uso"] == uso).ToList();
if (casos.Any(c => c["categoria"] == "" || c["urgencia"] == "" || c["revision"] == ""))
{
    Console.Error.WriteLine("Faltan respuestas de la persona en el CSV.");
    return 1;
}

var ia = new ClasificadorOllama(http, opciones);
await ia.ClasificarAsync("Hola", catalogo, default); // Carga el modelo para no contar ese tiempo.

Console.WriteLine($"## {modelo} · {uso} · instrucciones {ia.VersionInstrucciones(catalogo)}\n");
Console.WriteLine("| Caso | Persona | IA y reglas | Fallos |\n|---|---|---|---|");
int categorias = 0, urgencias = 0, revisiones = 0, todo = 0, enviosMalos = 0;
var tiempos = new List<double>();
foreach (var caso in casos)
{
    var marca = Stopwatch.GetTimestamp();
    var decision = Evaluador.Evaluar(caso["mensaje"], await ia.ClasificarAsync(caso["mensaje"], catalogo, default), catalogo);
    tiempos.Add(Stopwatch.GetElapsedTime(marca).TotalSeconds);

    var revision = decision.RequiereRevision ? "si" : "no";
    var fallos = new List<string>();
    if (decision.Categoria == caso["categoria"]) categorias++; else fallos.Add("categoría");
    if (decision.Urgencia == caso["urgencia"]) urgencias++; else fallos.Add("urgencia");
    if (revision == caso["revision"]) revisiones++; else fallos.Add("revisión");
    if (fallos.Count == 0) todo++;
    if (!decision.RequiereRevision && decision.Categoria != caso["categoria"]) enviosMalos++;

    Console.WriteLine($"| {caso["id"]} | {caso["categoria"]}, {caso["urgencia"]}, {caso["revision"]} "
        + $"| {decision.Categoria}, {decision.Urgencia}, {revision} | {string.Join(", ", fallos)} |");
}

Console.WriteLine($"\nCategoría {categorias}/{casos.Count} · Urgencia {urgencias}/{casos.Count} · Revisión {revisiones}/{casos.Count} · Todo {todo}/{casos.Count}");
Console.WriteLine($"Enviadas al departamento equivocado sin revisión: {enviosMalos} · Tiempo medio: {tiempos.Average():0.0} s");
return 0;

async Task<int> MedirRespuestasAsync(string prueba)
{
    using var ejemplos = JsonDocument.Parse(File.ReadAllText($"{Ajustes}.Development.json"));
    Opcion[] aprendida = prueba == "aprendida" ? [new("descuento por cantidad", "pregunta por descuentos al comprar mucha cantidad",
        "«Si compras 1.000 unidades o más del mismo producto, te hacemos un 10 % de descuento.»")] : [];
    Opcion[] lista = [
        .. catalogo.Respuestas.Select(r => new Opcion(r.Codigo, r.Cuando, $"«{r.Texto}»")), .. aprendida, FuentePedidos.Opcion,
        .. ejemplos.RootElement.GetProperty("DatosDeEjemplo").GetProperty("Productos").Deserialize<ProductoDeEjemplo[]>()!
            .OrderBy(p => p.Codigo).Select(p => FuenteProductos.Opcion(p.Codigo, p.Nombre))];
    var elector = new ElectorOllama(http, opciones);
    var filas = Leer("datos/respuestas-anteriores.csv").ToList();
    RespuestaAnterior[] anteriores = [.. filas.Select(f => new RespuestaAnterior(f["pregunta"], f["respuesta"]))];
    async Task<string> ElegirAsync(string mensaje) => prueba != "sugerencias"
        ? await elector.ElegirAsync(mensaje, lista, default) ?? Catalogo.Ninguna
        : await elector.ElegirParecidaAsync(mensaje, anteriores, default) is { } a ? filas[Array.IndexOf(anteriores, a)]["id"] : Catalogo.Ninguna;
    await ElegirAsync("Hola"); // Carga el modelo.

    Console.WriteLine($"## {modelo} · {uso} · {prueba}\n\n| Caso | Esperada | Elegida | Fallo |\n|---|---|---|---|");
    int total = 0, aciertos = 0, equivocadas = 0, aPersona = 0;
    var marca = Stopwatch.GetTimestamp();
    foreach (var caso in Leer("datos/respuestas-prueba.csv").Where(c => c["uso"] == uso && c["prueba"] == prueba))
    {
        var elegida = await ElegirAsync(caso["mensaje"]);
        var fallo = elegida == caso["respuesta"] ? "" : elegida == Catalogo.Ninguna ? "ninguna sin necesidad" : "equivocada";
        total++;
        if (fallo == "") aciertos++; else if (elegida == Catalogo.Ninguna) aPersona++; else equivocadas++;
        Console.WriteLine($"| {caso["id"]} | {caso["respuesta"]} | {elegida} | {fallo} |");
    }
    Console.WriteLine($"\nCorrectas {aciertos}/{total} · Equivocadas {equivocadas} · Ninguna sin necesidad {aPersona} "
        + $"· Tiempo medio: {Stopwatch.GetElapsedTime(marca).TotalSeconds / total:0.0} s");
    return 0;
}

static IEnumerable<Dictionary<string, string>> Leer(string ruta)
{
    using var lector = new TextFieldParser(ruta, Encoding.UTF8) { HasFieldsEnclosedInQuotes = true };
    lector.SetDelimiters(";");
    var columnas = lector.ReadFields()!;
    while (lector.ReadFields() is { } fila)
        yield return columnas.Zip(fila).ToDictionary(par => par.First, par => par.Second);
}

static Catalogo LeerCatalogo(string ruta)
{
    using var documento = JsonDocument.Parse(File.ReadAllText(ruta));
    var inicial = documento.RootElement.GetProperty("CatalogoInicial");
    string[] Lista(string nombre) => inicial.GetProperty(nombre).Deserialize<string[]>()!;
    return new(
        inicial.GetProperty("Categorias").Deserialize<Categoria[]>()!, Lista("Urgencias"),
        Lista("ExpresionesDeRevision"), inicial.GetProperty("Guia").GetString(),
        inicial.GetProperty("Respuestas").Deserialize<RespuestaPreparada[]>());
}
