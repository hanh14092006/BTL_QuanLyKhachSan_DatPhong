using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// QuanTri, LeTan: toàn quyền. KeToan: chỉ xem. KhachHang: chỉ đơn của mình.
[ApiController]
[Route("api")]
public class DatPhongController : ControllerBase
{
    private const string XemDuoc = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KeToan + "," + VaiTros.KhachHang;
    private const string SuaDuoc = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KhachHang;

    private readonly DatPhongService _service;
    public DatPhongController(DatPhongService service) => _service = service;

    // Lấy từ token, không bao giờ nhận từ client
    private int? ChiCuaToi => User.IsInRole(VaiTros.KhachHang) ? int.Parse(User.FindFirst("sub")!.Value) : null;

    [Authorize(Roles = XemDuoc)]
    [HttpGet("phong-trong")]
    public async Task<IActionResult> PhongTrong([FromQuery] TimPhongRequest yeuCau) =>
        Ok(await _service.TimPhongTrongAsync(yeuCau));

    [Authorize(Roles = XemDuoc)]
    [HttpGet("dat-phong")]
    public async Task<IActionResult> DanhSach([FromQuery] LocDatPhong loc) =>
        Ok(await _service.DanhSachAsync(loc, ChiCuaToi));

    [Authorize(Roles = XemDuoc)]
    [HttpGet("dat-phong/{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id, ChiCuaToi));

    [Authorize(Roles = SuaDuoc)]
    [HttpPost("dat-phong")]
    public async Task<IActionResult> Tao(TaoDatPhongRequest yeuCau,
        [FromHeader(Name = "Idempotency-Key")] string? khoaGuiTrung)
    {
        var don = await _service.TaoAsync(yeuCau, khoaGuiTrung, ChiCuaToi);
        return CreatedAtAction(nameof(LayTheoId), new { id = don.Id }, don);
    }

    [Authorize(Roles = SuaDuoc)]
    [HttpPut("dat-phong/{id:int}")]
    public async Task<IActionResult> Sua(int id, SuaDatPhongRequest yeuCau) =>
        Ok(await _service.SuaAsync(id, yeuCau, ChiCuaToi));

    [Authorize(Roles = SuaDuoc)]
    [HttpPost("dat-phong/{id:int}/huy")]
    public async Task<IActionResult> Huy(int id, HuyDatPhongRequest yeuCau) =>
        Ok(await _service.HuyAsync(id, yeuCau, ChiCuaToi));
}
