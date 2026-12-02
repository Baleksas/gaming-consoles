using Microsoft.AspNetCore.Mvc;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Services;

namespace RetroConsoles.Api.Controllers;

[ApiController]
[Route("api/manufacturers")]
public class ManufacturersController(ManufacturerService manufacturers) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ManufacturerDto>>> GetAll(CancellationToken ct) =>
        Ok(await manufacturers.ListAsync(ct));
}
