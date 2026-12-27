using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/nguoi-dung")]
[Authorize(Roles = VaiTros.QuanTri)]   // cả controller chỉ dành cho quản trị
public class NguoiDungController : ControllerBase
{
    private readonly NguoiDungService _service;
    public NguoiDungController(NguoiDungService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocNguoiDung loc) =>
        Ok(await _service.DanhSachAsync(loc));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Lay(int id) => Ok(await _service.LayAsync(id));

    [HttpPost]
    public async Task<IActionResult> Them(LuuNguoiDungRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(Lay), new { id = moi.Id }, moi);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuNguoiDungRequest yeuCau) =>
        Ok(await _service.SuaAsync(id, yeuCau, int.Parse(User.FindFirst("sub")!.Value)));
}
