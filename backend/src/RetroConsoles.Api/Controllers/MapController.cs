using Microsoft.AspNetCore.Mvc;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Services;

namespace RetroConsoles.Api.Controllers;

[ApiController]
[Route("api/map")]
public class MapController(MapService map) : ControllerBase
{
    [HttpGet("manufacturers")]
    public async Task<ActionResult<IReadOnlyList<MapManufacturerDto>>> GetManufacturers(CancellationToken ct) =>
        Ok(await map.ListManufacturersAsync(ct));
}
