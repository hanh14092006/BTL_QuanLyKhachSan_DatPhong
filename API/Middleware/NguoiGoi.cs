using BLL;

namespace API.Middleware;

public class NguoiGoi : INguoiGoi
{
    private readonly IHttpContextAccessor _http;
    public NguoiGoi(IHttpContextAccessor http) => _http = http;

    public int? Id => int.TryParse(_http.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

    public string? MaTheoVet => _http.HttpContext?.TraceIdentifier;

    public string? DiaChiIp
    {
        get
        {
            var http = _http.HttpContext;
            // Request đi qua Gateway nên IP thật của client nằm ở X-Forwarded-For
            var ip = http?.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim();
            if (string.IsNullOrEmpty(ip)) ip = http?.Connection.RemoteIpAddress?.ToString();
            return ip?.Length > 45 ? ip[..45] : ip;
        }
    }
}
