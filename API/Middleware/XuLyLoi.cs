using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Middleware;

// Mọi exception chưa được bắt đều đi qua đây, nên controller không cần try/catch.
public class XuLyLoi : IExceptionHandler
{
    private readonly IProblemDetailsService _problem;
    private readonly ILogger<XuLyLoi> _log;

    public XuLyLoi(IProblemDetailsService problem, ILogger<XuLyLoi> log)
    {
        _problem = problem;
        _log = log;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception loi, CancellationToken ct)
    {
        var nghiepVu = loi as LoiNghiepVu;
        if (nghiepVu is null) _log.LogError(loi, "Lỗi hệ thống");

        http.Response.StatusCode = nghiepVu?.MaHttp ?? 500;
        var chiTiet = new ProblemDetails
        {
            Status = http.Response.StatusCode,
            Title = nghiepVu is null ? "Lỗi hệ thống" : "Không thực hiện được yêu cầu",
            // Lỗi lạ: không trả thông tin nội bộ ra ngoài
            Detail = nghiepVu?.Message ?? "Vui lòng thử lại và gửi mã traceId cho quản trị.",
        };
        chiTiet.Extensions["maLoi"] = nghiepVu?.MaLoi ?? "LOI_HE_THONG";

        return await _problem.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = chiTiet
        });
    }
}
