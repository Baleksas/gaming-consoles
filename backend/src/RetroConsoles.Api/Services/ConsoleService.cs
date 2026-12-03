using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Data;
using RetroConsoles.Api.Errors;
using Console = RetroConsoles.Api.Domain.Console;

namespace RetroConsoles.Api.Services;

public class ConsoleService(AppDbContext db, TimeProvider time)
{
    // Keys are ConsoleDto's JSON names.
    private static readonly Dictionary<string, Sorting.SortColumn<Console>> SortColumns = new()
    {
        ["name"] = Sorting.By<Console, string>(c => c.Name),
        ["manufacturerName"] = Sorting.By<Console, string>(c => c.Manufacturer.Name),
        ["releaseYear"] = Sorting.By<Console, int>(c => c.ReleaseYear),
        ["unitsSold"] = Sorting.By<Console, long>(c => c.UnitsSold),
    };

    public async Task<IReadOnlyList<ConsoleDto>> ListAsync(ConsoleListQuery query, CancellationToken ct)
    {
        var consoles = db.Consoles.AsNoTracking();

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            consoles = consoles.Where(c => c.Name.Contains(search));

        if (query.ManufacturerId is { } manufacturerId)
            consoles = consoles.Where(c => c.ManufacturerId == manufacturerId);

        return await consoles
            .ApplySort(query, SortColumns)
            .ThenBy(c => c.Id)
            .Select(ConsoleDto.Projection)
            .ToListAsync(ct);
    }

    public async Task<ConsoleDto> GetAsync(int id, CancellationToken ct) =>
        await db.Consoles
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(ConsoleDto.Projection)
            .SingleOrDefaultAsync(ct)
        ?? throw NotFound(id);

    public async Task<ConsoleDto> CreateAsync(ConsoleRequest request, CancellationToken ct)
    {
        var console = new Console();
        await ApplyAsync(console, request, ct);

        db.Consoles.Add(console);
        await SaveAsync(console.Name, ct);

        return await GetAsync(console.Id, ct);
    }

    public async Task UpdateAsync(int id, ConsoleRequest request, CancellationToken ct)
    {
        var console = await db.Consoles.SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw NotFound(id);

        await ApplyAsync(console, request, ct);
        await SaveAsync(console.Name, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var console = await db.Consoles.SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw NotFound(id);

        db.Consoles.Remove(console);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Console console, ConsoleRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var manufacturerId = request.ManufacturerId!.Value;
        var releaseYear = request.ReleaseYear!.Value;

        var foundedYear = await db.Manufacturers
            .Where(m => m.Id == manufacturerId)
            .Select(m => (int?)m.FoundedYear)
            .SingleOrDefaultAsync(ct)
            ?? throw new DomainValidationException(
                nameof(ConsoleRequest.ManufacturerId), $"Manufacturer {manufacturerId} does not exist.");

        if (releaseYear > time.GetUtcNow().Year)
        {
            throw new DomainValidationException(
                nameof(ConsoleRequest.ReleaseYear), "Release year cannot be in the future.");
        }

        if (releaseYear < foundedYear)
        {
            throw new DomainValidationException(
                nameof(ConsoleRequest.ReleaseYear),
                $"Release year cannot be before the manufacturer was founded ({foundedYear}).");
        }

        // Match the database's case-insensitive unique index.
        var nameTaken = await db.Consoles.AnyAsync(
            c => c.ManufacturerId == manufacturerId && c.Name == name && c.Id != console.Id, ct);
        if (nameTaken)
        {
            throw DuplicateName(name);
        }

        console.Name = name;
        console.ManufacturerId = manufacturerId;
        console.ReleaseYear = releaseYear;
        console.UnitsSold = request.UnitsSold!.Value;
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
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new ConflictException("The manufacturer was deleted while the console was being saved.");
        }
    }

    private static NotFoundException NotFound(int id) => new($"Console {id} was not found.");

    private static ConflictException DuplicateName(string name) =>
        new($"This manufacturer already has a console named '{name}'.");
}
