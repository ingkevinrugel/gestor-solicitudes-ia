using GestorSolicitudes.Infraestructura;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GestorSolicitudes.Api;

internal sealed class SaludBaseDeDatos(GestorContexto contexto) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext _, CancellationToken cancelacion = default) =>
        await contexto.Database.CanConnectAsync(cancelacion) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
}
