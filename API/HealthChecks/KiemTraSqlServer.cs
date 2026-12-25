using DAL;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace API.HealthChecks;

public class KiemTraSqlServer : IHealthCheck
{
    private readonly KetNoiCsdl _csdl;
    public KiemTraSqlServer(KetNoiCsdl csdl) => _csdl = csdl;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await _csdl.KiemTraAsync();
            return HealthCheckResult.Healthy();
        }
        catch (Exception loi)
        {
            return HealthCheckResult.Unhealthy("Không kết nối được SQL Server", loi);
        }
    }
}
