using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// QuanTri, LeTan: toàn quyền. KeToan: chỉ xem. KhachHang: chỉ hồ sơ của mình.
[ApiController]
[Route("api/khach-hang")]
public class KhachHangController : ControllerBase
{
    private const string XemDuoc = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KeToan + "," + VaiTros.KhachHang;
    private const string SuaDuoc = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KhachHang;
    private const string QuanLy = VaiTros.QuanTri + "," + VaiTros.LeTan;

    private readonly KhachHangService _service;
    public KhachHangController(KhachHangService service) => _service = service;

    // Lấy từ token, không bao giờ nhận từ client
    private int? ChiCuaToi => User.IsInRole(VaiTros.KhachHang) ? int.Parse(User.FindFirst("sub")!.Value) : null;

    [Authorize(Roles = XemDuoc)]
    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocKhachHang loc) =>
        Ok(await _service.DanhSachAsync(loc, ChiCuaToi));

    [Authorize(Roles = XemDuoc)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id, ChiCuaToi));

    [Authorize(Roles = QuanLy)]
    [HttpPost]
    public async Task<IActionResult> Them(LuuKhachHangRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(LayTheoId), new { id = moi.Id }, moi);
    }

    [Authorize(Roles = SuaDuoc)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuKhachHangRequest yeuCau) =>
        Ok(await _service.SuaAsync(id, yeuCau, ChiCuaToi));

    [Authorize(Roles = QuanLy)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        await _service.XoaAsync(id);
        return NoContent();
    }
}
