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

    private readonly Dictionary<string, Categoria> _categorias;
    private readonly Dictionary<string, string> _urgencias;

    public Catalogo(
        IEnumerable<Categoria> categorias,
        IEnumerable<string> urgencias,
        IEnumerable<string>? expresionesDeRevision = null,
        string? guia = null)
    {
        _categorias = Indexar(categorias, c => c.Codigo, "categoría");
        _urgencias = Indexar(urgencias, u => u, "urgencia");
        ExpresionesDeRevision = [.. expresionesDeRevision ?? []];
        Guia = guia?.Trim() ?? "";

        if (_categorias.Values.Any(c => string.IsNullOrWhiteSpace(c.Responsable) || c.Responsable.Length > LongitudMaximaResponsable))
            throw new DatoNoValidoException($"Cada categoría necesita un responsable de hasta {LongitudMaximaResponsable} caracteres.");
        if (ExpresionesDeRevision.Any(e => string.IsNullOrWhiteSpace(e) || e.Length > LongitudMaximaExpresion))
            throw new DatoNoValidoException("Las expresiones de revisión no pueden estar vacías ni superar los 200 caracteres.");
        if (Guia.Length > LongitudMaximaGuia)
            throw new DatoNoValidoException($"La guía de clasificación supera los {LongitudMaximaGuia} caracteres.");
    }

    public IReadOnlyCollection<Categoria> Categorias => _categorias.Values;
    public IReadOnlyCollection<string> Urgencias => _urgencias.Values;

    /// <summary>Si aparecen en el mensaje, decide una persona.</summary>
    public IReadOnlyList<string> ExpresionesDeRevision { get; }

    /// <summary>Explica a la IA cuándo usar cada categoría y urgencia. Puede estar vacía.</summary>
    public string Guia { get; }

    public Categoria? BuscarCategoria(string? codigo) =>
        codigo is not null && _categorias.TryGetValue(codigo.Trim(), out var categoria) ? categoria : null;

    public string? BuscarUrgencia(string? codigo) =>
        codigo is not null && _urgencias.TryGetValue(codigo.Trim(), out var urgencia) ? urgencia : null;

    private static Dictionary<string, T> Indexar<T>(IEnumerable<T> elementos, Func<T, string> codigo, string nombre)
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
        return indice.Count > 0 ? indice : throw new DatoNoValidoException($"Hace falta al menos una {nombre}.");
    }
}
