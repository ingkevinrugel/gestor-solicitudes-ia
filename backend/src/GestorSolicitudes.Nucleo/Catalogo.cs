namespace GestorSolicitudes.Nucleo;

/// <summary>Un dato recibido no cumple las reglas. El mensaje se puede mostrar a quien lo envió.</summary>
public sealed class DatoNoValidoException(string mensaje) : Exception(mensaje);

public sealed record Categoria(string Codigo, string Responsable, bool ExigeRevision = false);

/// <summary>
/// Configuración de un negocio. Cambiarla permite usar el núcleo en otro caso sin tocar código.
/// </summary>
public sealed class Catalogo
{
    public const int LongitudMaximaCodigo = 100;
    public const int LongitudMaximaResponsable = 200;
    public const int LongitudMaximaExpresion = 200;
    public const int LongitudMaximaGuia = 4_000;
    public const int LongitudMaximaCuando = 300;
    public const int LongitudMaximaTexto = 2_000;

    /// <summary>Lo que contesta la IA cuando no sirve ninguna respuesta. No puede ser un código.</summary>
    public const string Ninguna = "ninguna";

    private readonly Dictionary<string, Categoria> _categorias;
    private readonly Dictionary<string, string> _urgencias;

    public Catalogo(
        IEnumerable<Categoria> categorias,
        IEnumerable<string> urgencias,
        IEnumerable<string>? expresionesDeRevision = null,
        string? guia = null,
        IEnumerable<RespuestaPreparada>? respuestas = null)
    {
        _categorias = Indexar(categorias, c => c.Codigo, "categoría");
        _urgencias = Indexar(urgencias, u => u, "urgencia");
        ExpresionesDeRevision = [.. expresionesDeRevision ?? []];
        Guia = guia?.Trim() ?? "";
        Respuestas = [.. Indexar(respuestas ?? [], r => r.Codigo, "respuesta", obligatoria: false).Values];

        if (_categorias.Values.Any(c => string.IsNullOrWhiteSpace(c.Responsable) || c.Responsable.Length > LongitudMaximaResponsable))
            throw new DatoNoValidoException($"Cada categoría necesita un responsable de hasta {LongitudMaximaResponsable} caracteres.");
        if (ExpresionesDeRevision.Any(e => string.IsNullOrWhiteSpace(e) || e.Length > LongitudMaximaExpresion))
            throw new DatoNoValidoException("Las expresiones de revisión no pueden estar vacías ni superar los 200 caracteres.");
        if (Guia.Length > LongitudMaximaGuia)
            throw new DatoNoValidoException($"La guía de clasificación supera los {LongitudMaximaGuia} caracteres.");
        foreach (var respuesta in Respuestas)
        {
            if (respuesta.Codigo.Equals(Ninguna, StringComparison.OrdinalIgnoreCase))
                throw new DatoNoValidoException($"Una respuesta no se puede llamar «{Ninguna}».");
            if (string.IsNullOrWhiteSpace(respuesta.Cuando) || respuesta.Cuando.Length > LongitudMaximaCuando)
                throw new DatoNoValidoException($"La respuesta «{respuesta.Codigo}» tiene que explicar cuándo se usa, en hasta {LongitudMaximaCuando} caracteres.");
            if (string.IsNullOrWhiteSpace(respuesta.Texto) || respuesta.Texto.Length > LongitudMaximaTexto)
                throw new DatoNoValidoException($"La respuesta «{respuesta.Codigo}» necesita un texto de hasta {LongitudMaximaTexto} caracteres.");
        }
    }

    public IReadOnlyCollection<Categoria> Categorias => _categorias.Values;

    /// <summary>De la más a la menos urgente.</summary>
    public IReadOnlyCollection<string> Urgencias => _urgencias.Values;

    /// <summary>Se envían sin que intervenga una persona cuando la IA reconoce la pregunta.</summary>
    public IReadOnlyList<RespuestaPreparada> Respuestas { get; }

    /// <summary>Si aparecen en el mensaje, decide una persona.</summary>
    public IReadOnlyList<string> ExpresionesDeRevision { get; }

    /// <summary>Explica a la IA cuándo usar cada categoría y urgencia. Puede estar vacía.</summary>
    public string Guia { get; }

    public Categoria? BuscarCategoria(string? codigo) =>
        codigo is not null && _categorias.TryGetValue(codigo.Trim(), out var categoria) ? categoria : null;

    public string? BuscarUrgencia(string? codigo) =>
        codigo is not null && _urgencias.TryGetValue(codigo.Trim(), out var urgencia) ? urgencia : null;

    private static Dictionary<string, T> Indexar<T>(IEnumerable<T> elementos, Func<T, string> codigo, string nombre, bool obligatoria = true)
    {
        var indice = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        foreach (var elemento in elementos)
        {
            if (string.IsNullOrWhiteSpace(codigo(elemento)))
                throw new DatoNoValidoException($"Hay una {nombre} sin código.");
            if (codigo(elemento) != codigo(elemento).Trim())
                throw new DatoNoValidoException($"El código «{codigo(elemento)}» tiene espacios al principio o al final.");
            if (codigo(elemento).Length > LongitudMaximaCodigo)
                throw new DatoNoValidoException($"El código de una {nombre} supera los {LongitudMaximaCodigo} caracteres.");
            if (!indice.TryAdd(codigo(elemento).Trim(), elemento))
                throw new DatoNoValidoException($"La {nombre} «{codigo(elemento)}» está repetida.");
        }
        return indice.Count > 0 || !obligatoria ? indice : throw new DatoNoValidoException($"Hace falta al menos una {nombre}.");
    }
}
