using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Data;
using RetroConsoles.Api.Domain;
using RetroConsoles.Api.Errors;

namespace RetroConsoles.Api.Services;

public class ManufacturerService(AppDbContext db, TimeProvider time)
{
    // Keys are ManufacturerDto's JSON names.
    private static readonly Dictionary<string, Sorting.SortColumn<Manufacturer>> SortColumns = new()
    {
        ["name"] = Sorting.By<Manufacturer, string>(m => m.Name),
        ["country"] = Sorting.By<Manufacturer, string>(m => m.Country),
        ["headquartersCity"] = Sorting.By<Manufacturer, string>(m => m.HeadquartersCity),
        ["foundedYear"] = Sorting.By<Manufacturer, int>(m => m.FoundedYear),
    };

    public async Task<IReadOnlyList<ManufacturerDto>> ListAsync(ListQuery query, CancellationToken ct)
    {
        var filtered = db.Manufacturers.AsNoTracking();

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            filtered = filtered.Where(m =>
                m.Name.Contains(search) || m.Country.Contains(search) || m.HeadquartersCity.Contains(search));
        }

        var manufacturers = await filtered
            .ApplySort(query, SortColumns)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);

        return manufacturers.Select(ManufacturerDto.From).ToList();
    }

    public async Task<ManufacturerDto> GetAsync(int id, CancellationToken ct)
    {
        var manufacturer = await db.Manufacturers.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, ct)
            ?? throw NotFound(id);

        return ManufacturerDto.From(manufacturer);
    }

    public async Task<ManufacturerDto> CreateAsync(ManufacturerRequest request, CancellationToken ct)
    {
        var manufacturer = new Manufacturer();
        await ApplyAsync(manufacturer, request, ct);

        db.Manufacturers.Add(manufacturer);
        await SaveAsync(manufacturer.Name, ct);

        return ManufacturerDto.From(manufacturer);
    }

    public async Task UpdateAsync(int id, ManufacturerRequest request, CancellationToken ct)
    {
        var manufacturer = await db.Manufacturers.SingleOrDefaultAsync(m => m.Id == id, ct)
            ?? throw NotFound(id);

        await ApplyAsync(manufacturer, request, ct);
        await SaveAsync(manufacturer.Name, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var manufacturer = await db.Manufacturers.SingleOrDefaultAsync(m => m.Id == id, ct)
            ?? throw NotFound(id);

        var consoleCount = await db.Consoles.CountAsync(c => c.ManufacturerId == id, ct);
        if (consoleCount > 0)
        {
            throw HasConsoles(manufacturer.Name, consoleCount);
        }

        db.Manufacturers.Remove(manufacturer);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // The FK (Restrict) catches a console added between the check and the delete.
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw HasConsoles(manufacturer.Name, consoleCount: null);
        }
    }

    private async Task ApplyAsync(Manufacturer manufacturer, ManufacturerRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var foundedYear = request.FoundedYear!.Value;

        if (foundedYear > time.GetUtcNow().Year)
        {
            throw new DomainValidationException(
                nameof(ManufacturerRequest.FoundedYear), "Founded year cannot be in the future.");
        }

        // Match the database's case-insensitive unique index.
        var nameTaken = await db.Manufacturers.AnyAsync(m => m.Name == name && m.Id != manufacturer.Id, ct);
        if (nameTaken)
        {
            throw DuplicateName(name);
        }

        // New manufacturers have no consoles to validate.
        if (manufacturer.Id != 0)
        {
            var earliestConsole = await db.Consoles
                .Where(c => c.ManufacturerId == manufacturer.Id)
                .OrderBy(c => c.ReleaseYear)
                .Select(c => new { c.Name, c.ReleaseYear })
                .FirstOrDefaultAsync(ct);

            if (earliestConsole is not null && foundedYear > earliestConsole.ReleaseYear)
            {
                throw new ConflictException(
                    $"Founded year {foundedYear} is after the release of {earliestConsole.Name} " +
                    $"({earliestConsole.ReleaseYear}). Change that console's release year first.");
            }
        }

        manufacturer.Name = name;
        manufacturer.Country = request.Country.Trim();
        manufacturer.HeadquartersCity = request.HeadquartersCity.Trim();
        manufacturer.FoundedYear = foundedYear;
        manufacturer.Latitude = request.Latitude!.Value;
        manufacturer.Longitude = request.Longitude!.Value;
    }

    private async Task SaveAsync(string name, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw DuplicateName(name);
        }
    }

    private static NotFoundException NotFound(int id) => new($"Manufacturer {id} was not found.");

    private static ConflictException DuplicateName(string name) =>
        new($"A manufacturer named '{name}' already exists.");

    private static ConflictException HasConsoles(string name, int? consoleCount) =>
        new($"{name} still has {(consoleCount is null ? "consoles" : $"{consoleCount} console(s)")}. " +
            "Delete or move them to another manufacturer first.");
}
