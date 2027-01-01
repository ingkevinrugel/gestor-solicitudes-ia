using GestorSolicitudes.Nucleo;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Infraestructura;

public sealed class RepositorioSolicitudes(GestorContexto contexto) : IRepositorioSolicitudes
{
    public Task<Solicitud?> BuscarAsync(Guid id, CancellationToken cancelacion = default) =>
        contexto.Solicitudes.AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id, cancelacion);

    public Task<Solicitud?> BuscarPorMensajeAsync(long mensaje, CancellationToken cancelacion = default) =>
        contexto.Solicitudes.AsSplitQuery().FirstOrDefaultAsync(s => s.Mensajes.Any(m => m.Id == mensaje), cancelacion);

    public Task<Solicitud?> BuscarPorEnvioAsync(string canal, string idExterno, CancellationToken cancelacion = default) =>
        contexto.Solicitudes.AsSplitQuery().FirstOrDefaultAsync(s => s.Canal == canal && s.IdExterno == idExterno, cancelacion);

    public Task<Guid?> BuscarRepetidaAsync(string huella, DateTimeOffset desde, CancellationToken cancelacion = default) =>
        contexto.Solicitudes
            .Where(s => s.Huella == huella && s.RecibidaEn >= desde)
            .OrderByDescending(s => s.RecibidaEn)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancelacion);

    public async Task<bool> AgregarAsync(Solicitud solicitud, CancellationToken cancelacion = default)
    {
        contexto.Solicitudes.Add(solicitud);
        try
        {
            await contexto.SaveChangesAsync(cancelacion);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            contexto.Entry(solicitud).State = EntityState.Detached;
            return false;
        }
    }

    public async Task GuardarAsync(CancellationToken cancelacion = default)
    {
        try
        {
            await contexto.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateConcurrencyException error)
        {
            throw new ConflictoDeEdicionException("La solicitud cambió mientras se editaba. Hay que cargarla de nuevo.", error);
        }
    }
}
