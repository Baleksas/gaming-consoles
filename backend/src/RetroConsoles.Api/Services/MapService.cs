using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Data;

namespace RetroConsoles.Api.Services;

public class MapService(AppDbContext db)
{
    public async Task<IReadOnlyList<MapManufacturerDto>> ListManufacturersAsync(CancellationToken ct) =>
        await db.Manufacturers
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(MapManufacturerDto.Projection)
            .ToListAsync(ct);
}
