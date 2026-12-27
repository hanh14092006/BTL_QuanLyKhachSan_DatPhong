using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// Xem bảng giá: nhân viên. Tra giá: mọi người đã đăng nhập. Thêm, sửa, xoá: QuanTri.
[ApiController]
[Route("api/bang-gia")]
public class BangGiaController : ControllerBase
{
    private const string NhanVien = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KeToan;

    private readonly BangGiaService _service;
    public BangGiaController(BangGiaService service) => _service = service;

    [Authorize(Roles = NhanVien)]
    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocBangGia loc) => Ok(await _service.DanhSachAsync(loc));

    [Authorize(Roles = NhanVien)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id));

    [Authorize(Roles = VaiTros.QuanTri + "," + VaiTros.KeToan)]
    [HttpGet("{id:int}/lich-su")]
    public async Task<IActionResult> LichSu(int id) => Ok(await _service.LichSuAsync(id));

    [HttpGet("tra-gia")]
    public async Task<IActionResult> TraGia([FromQuery] TraGiaRequest yeuCau) => Ok(await _service.TraGiaAsync(yeuCau));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPost]
    public async Task<IActionResult> Them(LuuBangGiaRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(LayTheoId), new { id = moi.Id }, moi);
    }

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuBangGiaRequest yeuCau) => Ok(await _service.SuaAsync(id, yeuCau));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        await _service.XoaAsync(id);
        return NoContent();
    }
}
