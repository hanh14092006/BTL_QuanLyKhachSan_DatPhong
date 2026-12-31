using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// Nhận/trả phòng, chuyển phòng, minibar: chỉ QuanTri và LeTan
[ApiController]
[Route("api")]
[Authorize(Roles = VaiTros.QuanTri + "," + VaiTros.LeTan)]
public class LuuTruController : ControllerBase
{
    private readonly LuuTruService _service;
    public LuuTruController(LuuTruService service) => _service = service;

    [HttpPost("dat-phong/{id:int}/nhan-phong")]
    public async Task<IActionResult> NhanPhong(int id, NhanPhongRequest yeuCau) =>
        Ok(await _service.NhanPhongAsync(id, yeuCau));

    [HttpPost("nhan-phong-vang-lai")]
    public async Task<IActionResult> VangLai(NhanPhongVangLaiRequest yeuCau,
        [FromHeader(Name = "Idempotency-Key")] string? khoaGuiTrung)
    {
        var don = await _service.NhanVangLaiAsync(yeuCau, khoaGuiTrung);
        return Created($"/api/dat-phong/{don.Id}", don);
    }

    [HttpPost("dat-phong/{id:int}/chuyen-phong")]
    public async Task<IActionResult> ChuyenPhong(int id, ChuyenPhongRequest yeuCau) =>
        Ok(await _service.ChuyenPhongAsync(id, yeuCau));

    [HttpPost("dat-phong/{id:int}/tra-phong")]
    public async Task<IActionResult> TraPhong(int id, TraPhongRequest yeuCau) =>
        Ok(await _service.TraPhongAsync(id, yeuCau));

    [HttpPost("phieu/{id:int}/khoan")]
    public async Task<IActionResult> ThemKhoan(int id, ThemKhoanRequest yeuCau) =>
        StatusCode(StatusCodes.Status201Created, await _service.ThemKhoanAsync(id, yeuCau));

    [HttpDelete("phieu/{id:int}/khoan/{khoanId:int}")]
    public async Task<IActionResult> XoaKhoan(int id, int khoanId, XoaKhoanRequest yeuCau)
    {
        await _service.XoaKhoanAsync(id, khoanId, yeuCau);
        return NoContent();
    }
}
