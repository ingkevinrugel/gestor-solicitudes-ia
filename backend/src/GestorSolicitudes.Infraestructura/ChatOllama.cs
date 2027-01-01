using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Infraestructura;

public sealed record OpcionesOllama
{
    public Uri Url { get; init; } = new("http://localhost:11434/");

    /// <summary>Sin modelo, todas las solicitudes pasan a revisión humana.</summary>
    public string Modelo { get; init; } = "";

    public TimeSpan EsperaMaxima { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>Tokens que caben entre instrucciones, mensaje y respuesta.</summary>
    public int Contexto { get; init; } = 8192;
}

/// <summary>Pide al modelo una respuesta con una forma fija. El mensaje del cliente viaja aparte, como dato.</summary>
internal static class ChatOllama
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // Sin esto, el modelo recibiría «\u00F3» en lugar de «ó».
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <returns>Nulo si la respuesta no se puede leer: no es una avería, pero tampoco vale.</returns>
    public static async Task<T?> PedirAsync<T>(
        HttpClient http, OpcionesOllama opciones, string instrucciones, string mensaje, object formato, CancellationToken cancelacion) where T : class
    {
        var peticion = new
        {
            model = opciones.Modelo,
            stream = false,
            think = false,
            // Si el mensaje no cabe, Ollama debe dar un error en lugar de recortarlo sin avisar.
            truncate = false,
            messages = new[]
            {
                new { role = "system", content = instrucciones },
                new { role = "user", content = JsonSerializer.Serialize(new { mensaje }, Json) }
            },
            format = formato,
            options = new { temperature = 0, seed = 1, num_ctx = opciones.Contexto }
        };

        string? contenido;
        try
        {
            using var respuesta = await http.PostAsJsonAsync("api/chat", peticion, Json, cancelacion);
            respuesta.EnsureSuccessStatusCode();
            contenido = (await respuesta.Content.ReadFromJsonAsync<RespuestaOllama>(Json, cancelacion))?.Message?.Content;
        }
        catch (Exception error) when (
            error is HttpRequestException or JsonException
            || (error is OperationCanceledException && !cancelacion.IsCancellationRequested))
        {
            throw new ClasificadorNoDisponibleException($"El modelo «{opciones.Modelo}» no responde.", error);
        }

        try
        {
            return contenido is null ? null : JsonSerializer.Deserialize<T>(contenido, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record RespuestaOllama(MensajeOllama? Message);
    private sealed record MensajeOllama(string? Content);
}
