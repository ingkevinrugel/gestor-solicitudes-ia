using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Api;

/// <summary>Mientras no haya un modelo configurado, al cliente le contesta siempre una persona.</summary>
internal sealed class SinElector : IElector
{
    public Task<string?> ElegirAsync(string mensaje, IReadOnlyList<Opcion> opciones, CancellationToken cancelacion) =>
        Task.FromResult<string?>(null);
}
