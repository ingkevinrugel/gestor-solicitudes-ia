namespace GestorSolicitudes.Nucleo;

public sealed record Categoria(string Codigo, string Responsable, bool ExigeRevision = false);

/// <summary>
/// Configuración de un negocio. Cambiarla permite usar el núcleo en otro caso sin tocar código.
/// </summary>
public sealed class Catalogo
{
    private readonly Dictionary<string, Categoria> _categorias;
    private readonly Dictionary<string, string> _urgencias;

    public Catalogo(
        IEnumerable<Categoria> categorias,
        IEnumerable<string> urgencias,
        IEnumerable<string>? expresionesDeRevision = null)
    {
        _categorias = Indexar(categorias, c => c.Codigo, "categoría");
        _urgencias = Indexar(urgencias, u => u, "urgencia");
        ExpresionesDeRevision = [.. expresionesDeRevision ?? []];

        if (_categorias.Values.Any(c => string.IsNullOrWhiteSpace(c.Responsable)))
            throw new ArgumentException("Todas las categorías necesitan un responsable.", nameof(categorias));
        if (ExpresionesDeRevision.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Las expresiones de revisión no pueden estar vacías.", nameof(expresionesDeRevision));
    }

    public IReadOnlyCollection<Categoria> Categorias => _categorias.Values;
    public IReadOnlyCollection<string> Urgencias => _urgencias.Values;

    /// <summary>Si aparecen en el mensaje, decide una persona.</summary>
    public IReadOnlyList<string> ExpresionesDeRevision { get; }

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
                throw new ArgumentException($"Hay una {nombre} sin código.");
            if (!indice.TryAdd(codigo(elemento).Trim(), elemento))
                throw new ArgumentException($"La {nombre} «{codigo(elemento)}» está repetida.");
        }
        return indice.Count > 0 ? indice : throw new ArgumentException($"Hace falta al menos una {nombre}.");
    }
}
