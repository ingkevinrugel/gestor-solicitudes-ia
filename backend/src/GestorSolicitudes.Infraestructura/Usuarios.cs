using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Infraestructura;

/// <summary>Persona que entra en la aplicación. Solo se guarda el resumen de su contraseña.</summary>
public sealed class Usuario
{
    public const int LongitudMaximaCuenta = 100;
    public const int LongitudMaximaNombre = 200;

    public int Id { get; init; }

    /// <summary>Con lo que inicia sesión, siempre en minúsculas.</summary>
    public required string Cuenta { get; init; }

    /// <summary>El que aparece en el historial de cambios.</summary>
    public required string Nombre { get; init; }

    public string HashClave { get; set; } = "";
}

public sealed class RepositorioUsuarios(GestorContexto contexto)
{
    public static string Normalizar(string? cuenta) => cuenta?.Trim().ToLowerInvariant() ?? "";

    public Task<bool> HayAlgunoAsync(CancellationToken cancelacion = default) =>
        contexto.Set<Usuario>().AnyAsync(cancelacion);

    public Task<Usuario?> BuscarAsync(string? cuenta, CancellationToken cancelacion = default)
    {
        var normalizada = Normalizar(cuenta);
        return contexto.Set<Usuario>().AsNoTracking().FirstOrDefaultAsync(u => u.Cuenta == normalizada, cancelacion);
    }

    public Task AgregarAsync(Usuario usuario, CancellationToken cancelacion = default)
    {
        contexto.Add(usuario);
        return contexto.SaveChangesAsync(cancelacion);
    }
}
