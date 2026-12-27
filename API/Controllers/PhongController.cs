using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// Xem: nhân viên. Thêm, sửa, xoá: QuanTri. Đổi trạng thái (dọn phòng, bảo trì): QuanTri, LeTan.
[ApiController]
[Route("api/phong")]
[Authorize(Roles = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KeToan)]
public class PhongController : ControllerBase
{
    private readonly PhongService _service;
    public PhongController(PhongService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocPhong loc) => Ok(await _service.DanhSachAsync(loc));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPost]
    public async Task<IActionResult> Them(LuuPhongRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(LayTheoId), new { id = moi.Id }, moi);
    }

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuPhongRequest yeuCau) => Ok(await _service.SuaAsync(id, yeuCau));

    [Authorize(Roles = VaiTros.QuanTri + "," + VaiTros.LeTan)]
    [HttpPatch("{id:int}/trang-thai")]
    public async Task<IActionResult> DoiTrangThai(int id, DoiTrangThaiPhongRequest yeuCau) =>
        Ok(await _service.DoiTrangThaiAsync(id, yeuCau));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        await _service.XoaAsync(id);
        return NoContent();
    }
}
