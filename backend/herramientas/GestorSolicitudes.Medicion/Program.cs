// Compara un modelo con las respuestas de una persona, usando el clasificador y las reglas reales.
// Uso, desde la raíz: dotnet run --project backend/herramientas/GestorSolicitudes.Medicion -- <ajuste|medicion> <modelo>
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.VisualBasic.FileIO;

Console.OutputEncoding = Encoding.UTF8;
if (args is not [("ajuste" or "medicion") and var uso, var modelo])
{
    Console.Error.WriteLine("Uso: <ajuste|medicion> <modelo>");
    return 1;
}

var casos = Leer("datos/solicitudes-prueba.csv").Where(c => c["uso"] == uso).ToList();
if (casos.Any(c => c["categoria"] == "" || c["urgencia"] == "" || c["revision"] == ""))
{
    Console.Error.WriteLine("Faltan respuestas de la persona en el CSV.");
    return 1;
}

var catalogo = LeerCatalogo("backend/src/GestorSolicitudes.Api/appsettings.json");
var opciones = new OpcionesOllama { Modelo = modelo };
using var http = new HttpClient { BaseAddress = opciones.Url, Timeout = opciones.EsperaMaxima };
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
        Lista("ExpresionesDeRevision"), inicial.GetProperty("Guia").GetString());
}
