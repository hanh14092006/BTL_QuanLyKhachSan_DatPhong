using Serilog.Context;

namespace API.Middleware;

// Gắn một mã cho mỗi request; mã này có trong header, trong log và trong lỗi.
public class MaTruyVet
{
    private const string TenHeader = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    public MaTruyVet(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext http)
    {
        var ma = http.Request.Headers[TenHeader].ToString();
        // Chỉ nhận mã ngắn, chỉ gồm chữ số và gạch, để không ai chèn rác vào log
        if (ma.Length is 0 or > 64 || !ma.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            ma = Guid.NewGuid().ToString("N");

        http.TraceIdentifier = ma;
        http.Response.OnStarting(() =>
        {
            http.Response.Headers[TenHeader] = ma;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("MaTruyVet", ma))
        {
            await _next(http);
        }
    }
}
