using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Data;

namespace RetroConsoles.Api.Services;

public class ManufacturerService(AppDbContext db)
{
    public async Task<IReadOnlyList<ManufacturerDto>> ListAsync(CancellationToken ct) =>
        await db.Manufacturers
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new ManufacturerDto(m.Id, m.Name))
            .ToListAsync(ct);
}
