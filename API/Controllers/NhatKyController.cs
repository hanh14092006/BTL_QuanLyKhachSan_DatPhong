using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/nhat-ky")]
[Authorize(Roles = VaiTros.QuanTri)]
public class NhatKyController : ControllerBase
{
    private readonly NhatKyService _service;
    public NhatKyController(NhatKyService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> DanhSach([FromQuery] LocNhatKy loc) => Ok(await _service.DanhSachAsync(loc));
}
