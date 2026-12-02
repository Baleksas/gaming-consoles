using Microsoft.AspNetCore.Mvc;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Services;

namespace RetroConsoles.Api.Controllers;

[ApiController]
[Route("api/manufacturers")]
public class ManufacturersController(ManufacturerService manufacturers) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ManufacturerDto>>> GetAll([FromQuery] ListQuery query, CancellationToken ct) =>
        Ok(await manufacturers.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManufacturerDto>> GetById(int id, CancellationToken ct) =>
        Ok(await manufacturers.GetAsync(id, ct));

    [HttpPost]
    [ProducesResponseType<ManufacturerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManufacturerDto>> Create(ManufacturerRequest request, CancellationToken ct)
    {
        var created = await manufacturers.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, ManufacturerRequest request, CancellationToken ct)
    {
        await manufacturers.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await manufacturers.DeleteAsync(id, ct);
        return NoContent();
    }
}
