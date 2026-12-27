using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

// Xem: mọi người đã đăng nhập. Thêm, sửa, xoá: QuanTri.
[ApiController]
[Route("api/loai-phong")]
public class LoaiPhongController : ControllerBase
{
    private readonly LoaiPhongService _service;
    public LoaiPhongController(LoaiPhongService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocLoaiPhong loc) => Ok(await _service.DanhSachAsync(loc));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPost]
    public async Task<IActionResult> Them(LuuLoaiPhongRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(LayTheoId), new { id = moi.Id }, moi);
    }

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuLoaiPhongRequest yeuCau) => Ok(await _service.SuaAsync(id, yeuCau));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        await _service.XoaAsync(id);
        return NoContent();
    }
}
