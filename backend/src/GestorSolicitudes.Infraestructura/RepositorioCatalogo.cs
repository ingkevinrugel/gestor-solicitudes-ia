using System.Security.Cryptography;
using System.Text.Json;
using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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

internal sealed class RespuestaGuardada
{
    public required string Codigo { get; init; }
    public required string Cuando { get; init; }
    public required string Texto { get; init; }
    public int Orden { get; init; }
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
        var respuestas = await contexto.Set<RespuestaGuardada>().AsNoTracking().OrderBy(r => r.Orden).ToListAsync(cancelacion);
        return new Catalogo(
            categorias.Select(c => new Categoria(c.Codigo, c.Responsable, c.ExigeRevision)),
            urgencias.Select(u => u.Codigo),
            expresiones.Select(e => e.Texto),
            guia?.Texto,
            respuestas.Select(r => new RespuestaPreparada(r.Codigo, r.Cuando, r.Texto)));
    }

    /// <summary>Cambia cuando cambia cualquier dato del catálogo.</summary>
    public static string Version(Catalogo c) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { c.Categorias, c.Urgencias, c.ExpresionesDeRevision, c.Guia, c.Respuestas })));

    /// <summary>Sustituye todo el catálogo, o nada si falla.</summary>
    /// <param name="version">La del catálogo que se editó. Sin ella no se comprueba si otra persona lo cambió.</param>
    public async Task ReemplazarAsync(Catalogo catalogo, string? version = null, CancellationToken cancelacion = default)
    {
        await using var transaccion = await EsperarTurnoAsync(cancelacion);
        if (version is not null && version != Version(await CargarAsync(cancelacion)))
            throw new ConflictoDeEdicionException("Otra persona cambió la configuración mientras la editabas.");

        await contexto.Set<CategoriaGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<UrgenciaGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<ExpresionGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<GuiaGuardada>().ExecuteDeleteAsync(cancelacion);
        await contexto.Set<RespuestaGuardada>().ExecuteDeleteAsync(cancelacion);
        contexto.AddRange(catalogo.Categorias.Select((c, i) => new CategoriaGuardada
        {
            Codigo = c.Codigo, Responsable = c.Responsable, ExigeRevision = c.ExigeRevision, Orden = i
        }));
        contexto.AddRange(catalogo.Urgencias.Select((u, i) => new UrgenciaGuardada { Codigo = u, Orden = i }));
        contexto.AddRange(catalogo.ExpresionesDeRevision.Select(e => new ExpresionGuardada { Texto = e }));
        contexto.Add(new GuiaGuardada { Texto = catalogo.Guia });
        contexto.AddRange(catalogo.Respuestas.Select((r, i) => new RespuestaGuardada
        {
            Codigo = r.Codigo, Cuando = r.Cuando, Texto = r.Texto, Orden = i
        }));
        await contexto.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
    }

    /// <summary>Añade una respuesta a las que puede elegir la IA.</summary>
    /// <param name="guardar">Guarda la respuesta y los demás cambios pendientes: se guarda todo o nada. Sin él, solo la respuesta.</param>
    public async Task AgregarAsync(RespuestaPreparada nueva, Func<Task>? guardar = null, CancellationToken cancelacion = default)
    {
        await using var transaccion = await EsperarTurnoAsync(cancelacion);
        var c = await CargarAsync(cancelacion);
        _ = new Catalogo(c.Categorias, c.Urgencias, c.ExpresionesDeRevision, c.Guia, [.. c.Respuestas, nueva]); // Comprueba la nueva.
        contexto.Add(new RespuestaGuardada { Codigo = nueva.Codigo, Cuando = nueva.Cuando, Texto = nueva.Texto, Orden = c.Respuestas.Count });
        await (guardar?.Invoke() ?? contexto.SaveChangesAsync(cancelacion));
        await transaccion.CommitAsync(cancelacion);
    }

    /// <summary>Quien llegue a la vez espera aquí, y después ve los cambios del primero.</summary>
    private async Task<IDbContextTransaction> EsperarTurnoAsync(CancellationToken cancelacion)
    {
        var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        await contexto.Database.ExecuteSqlAsync(
            $"EXEC sp_getapplock @Resource = 'catalogo', @LockMode = 'Exclusive', @LockOwner = 'Transaction'", cancelacion);
        return transaccion;
    }
}
