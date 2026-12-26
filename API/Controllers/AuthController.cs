using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly XacThucService _service;
    public AuthController(XacThucService service) => _service = service;

    [HttpPost("dang-ky")]
    public async Task<IActionResult> DangKy(DangKyRequest yeuCau) =>
        StatusCode(StatusCodes.Status201Created, await _service.DangKyAsync(yeuCau));

    [HttpPost("dang-nhap")]
    public async Task<IActionResult> DangNhap(DangNhapRequest yeuCau) =>
        Ok(await _service.DangNhapAsync(yeuCau));

    [Authorize]   // phải có access token hợp lệ
    [HttpGet("toi")]
    public async Task<IActionResult> Toi() =>
        Ok(await _service.LayToiAsync(int.Parse(User.FindFirst("sub")!.Value)));
}
