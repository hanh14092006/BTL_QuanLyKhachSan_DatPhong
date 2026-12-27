using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly XacThucService _service;
    private readonly ILogger<AuthController> _log;
    public AuthController(XacThucService service, ILogger<AuthController> log)
    {
        _service = service;
        _log = log;
    }

    [AllowAnonymous]
    [HttpPost("dang-ky")]
    public async Task<IActionResult> DangKy(DangKyRequest yeuCau) =>
        StatusCode(StatusCodes.Status201Created, await _service.DangKyAsync(yeuCau));

    [AllowAnonymous]
    [HttpPost("dang-nhap")]
    public async Task<IActionResult> DangNhap(DangNhapRequest yeuCau) =>
        Ok(await _service.DangNhapAsync(yeuCau));

    [AllowAnonymous]
    [HttpPost("lam-moi")]
    public async Task<IActionResult> LamMoi(MaLamMoiRequest yeuCau) =>
        Ok(await _service.LamMoiAsync(yeuCau.RefreshToken));

    [AllowAnonymous]
    [HttpPost("dang-xuat")]
    public async Task<IActionResult> DangXuat(MaLamMoiRequest yeuCau)
    {
        await _service.DangXuatAsync(yeuCau.RefreshToken);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("quen-mat-khau")]
    public async Task<IActionResult> QuenMatKhau(QuenMatKhauRequest yeuCau)
    {
        try
        {
            await _service.QuenMatKhauAsync(yeuCau.Email);
        }
        catch (Exception loi)
        {
            // Lỗi gửi thư chỉ ghi log: nếu trả 500, người ngoài sẽ biết email này có tồn tại
            _log.LogError(loi, "Không gửi được thư đặt lại mật khẩu");
        }
        return Accepted();
    }

    [AllowAnonymous]
    [HttpPost("dat-lai-mat-khau")]
    public async Task<IActionResult> DatLaiMatKhau(DatLaiMatKhauRequest yeuCau)
    {
        await _service.DatLaiMatKhauAsync(yeuCau);
        return NoContent();
    }

    [Authorize]   // phải có access token hợp lệ
    [HttpGet("toi")]
    public async Task<IActionResult> Toi() =>
        Ok(await _service.LayToiAsync(int.Parse(User.FindFirst("sub")!.Value)));
}
