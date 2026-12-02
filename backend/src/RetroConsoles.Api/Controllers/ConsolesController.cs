using Microsoft.AspNetCore.Mvc;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Services;

namespace RetroConsoles.Api.Controllers;

[ApiController]
[Route("api/consoles")]
public class ConsolesController(ConsoleService consoles) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ConsoleDto>>> GetAll([FromQuery] ConsoleListQuery query, CancellationToken ct) =>
        Ok(await consoles.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsoleDto>> GetById(int id, CancellationToken ct) =>
        Ok(await consoles.GetAsync(id, ct));

    [HttpPost]
    [ProducesResponseType<ConsoleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConsoleDto>> Create(ConsoleRequest request, CancellationToken ct)
    {
        var created = await consoles.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, ConsoleRequest request, CancellationToken ct)
    {
        await consoles.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await consoles.DeleteAsync(id, ct);
        return NoContent();
    }
}
