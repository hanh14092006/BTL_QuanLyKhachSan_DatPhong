using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/dich-vu")]
[Authorize(Roles = VaiTros.QuanTri + "," + VaiTros.LeTan + "," + VaiTros.KeToan)]
public class DichVuController : ControllerBase
{
    private readonly DichVuService _service;
    public DichVuController(DichVuService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocDichVu loc) => Ok(await _service.DanhSachAsync(loc));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPost]
    public async Task<IActionResult> Them(LuuDichVuRequest yeuCau)
    {
        var moi = await _service.ThemAsync(yeuCau);
        return CreatedAtAction(nameof(LayTheoId), new { id = moi.Id }, moi);
    }

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Sua(int id, LuuDichVuRequest yeuCau) => Ok(await _service.SuaAsync(id, yeuCau));

    [Authorize(Roles = VaiTros.QuanTri)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        await _service.XoaAsync(id);
        return NoContent();
    }
}
