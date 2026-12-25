using BLL;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/loai-phong")]
public class LoaiPhongController : ControllerBase
{
    private readonly LoaiPhongService _service;
    public LoaiPhongController(LoaiPhongService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> LayTatCa() => Ok(await _service.LayTatCaAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoId(int id) => Ok(await _service.LayTheoIdAsync(id));
}
