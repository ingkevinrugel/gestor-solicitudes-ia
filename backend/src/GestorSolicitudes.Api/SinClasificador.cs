using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Api;

/// <summary>Mientras no haya un modelo configurado, todas las solicitudes pasan a revisión humana.</summary>
internal sealed class SinClasificador : IClasificador
{
    public string Modelo => "sin-configurar";
    public string VersionInstrucciones(Catalogo catalogo) => "0";

    public Task<Propuesta> ClasificarAsync(string mensaje, Catalogo catalogo, CancellationToken cancelacion) =>
        throw new ClasificadorNoDisponibleException("No hay ningún modelo configurado.");
}
