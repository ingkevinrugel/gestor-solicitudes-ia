using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Infraestructura;

internal sealed class CategoriaGuardada
{
    public required string Codigo { get; init; }
    public required string Responsable { get; init; }
    public bool ExigeRevision { get; init; }
    public int Orden { get; init; }
}

internal sealed class UrgenciaGuardada
{
    public required string Codigo { get; init; }
    public int Orden { get; init; }
}

internal sealed class ExpresionGuardada
{
    public int Id { get; init; }
    public required string Texto { get; init; }
}

/// <summary>Una sola fila con las explicaciones para la IA.</summary>
internal sealed class GuiaGuardada
{
    public int Id { get; init; }
    public required string Texto { get; init; }
}

public sealed class RepositorioCatalogo(GestorContexto contexto)
{
    public Task<bool> ExisteAsync(CancellationToken cancelacion = default) =>
        contexto.Set<CategoriaGuardada>().AnyAsync(cancelacion);

    public async Task<Catalogo> CargarAsync(CancellationToken cancelacion = default)
    {
        var categorias = await contexto.Set<CategoriaGuardada>().AsNoTracking().OrderBy(c => c.Orden).ToListAsync(cancelacion);
        var urgencias = await contexto.Set<UrgenciaGuardada>().AsNoTracking().OrderBy(u => u.Orden).ToListAsync(cancelacion);
        var expresiones = await contexto.Set<ExpresionGuardada>().AsNoTracking().OrderBy(e => e.Id).ToListAsync(cancelacion);
        var guia = await contexto.Set<GuiaGuardada>().AsNoTracking().OrderBy(g => g.Id).FirstOrDefaultAsync(cancelacion);
        return new Catalogo(
            categorias.Select(c => new Categoria(c.Codigo, c.Responsable, c.ExigeRevision)),
            urgencias.Select(u => u.Codigo),
            expresiones.Select(e => e.Texto),
            guia?.Texto);
    }

    /// <summary>Sustituye todo el catálogo, o nada si falla.</summary>
    public async Task ReemplazarAsync(Catalogo catalogo, CancellationToken cancelacion = default)
    {
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        await contexto.Set<CategoriaGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<UrgenciaGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<ExpresionGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<GuiaGuardada>().ExecuteDeleteAsync(cancelacion);
        contexto.AddRange(catalogo.Categorias.Select((c, i) => new CategoriaGuardada
        {
            Codigo = c.Codigo, Responsable = c.Responsable, ExigeRevision = c.ExigeRevision, Orden = i
        }));
        contexto.AddRange(catalogo.Urgencias.Select((u, i) => new UrgenciaGuardada { Codigo = u, Orden = i }));
        contexto.AddRange(catalogo.ExpresionesDeRevision.Select(e => new ExpresionGuardada { Texto = e }));
        contexto.Add(new GuiaGuardada { Texto = catalogo.Guia });
        await contexto.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
    }
}
