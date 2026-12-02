using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Data;
using RetroConsoles.Api.Domain;
using RetroConsoles.Api.Errors;

namespace RetroConsoles.Api.Services;

public class ManufacturerService(AppDbContext db)
{
    public async Task<IReadOnlyList<ManufacturerDto>> ListAsync(CancellationToken ct)
    {
        var manufacturers = await db.Manufacturers
            .AsNoTracking()
            .OrderBy(m => m.Name)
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

        db.Manufacturers.Remove(manufacturer);
        await db.SaveChangesAsync(ct);
    }

    // Normalises the request, checks business rules, and copies it onto the entity.
    // Shape rules (required, lengths, ranges) were already enforced by DataAnnotations.
    private async Task ApplyAsync(Manufacturer manufacturer, ManufacturerRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var foundedYear = request.FoundedYear!.Value;

        if (foundedYear > DateTime.UtcNow.Year)
        {
            throw new DomainValidationException(
                nameof(ManufacturerRequest.FoundedYear), "Founded year cannot be in the future.");
        }

        // The DB collation is case-insensitive, so this matches the unique index's behaviour.
        var nameTaken = await db.Manufacturers.AnyAsync(m => m.Name == name && m.Id != manufacturer.Id, ct);
        if (nameTaken)
        {
            throw DuplicateName(name);
        }

        manufacturer.Name = name;
        manufacturer.Country = request.Country.Trim();
        manufacturer.HeadquartersCity = request.HeadquartersCity.Trim();
        manufacturer.FoundedYear = foundedYear;
        manufacturer.Latitude = request.Latitude!.Value;
        manufacturer.Longitude = request.Longitude!.Value;
    }

    // The unique index is the last line of defence against a concurrent insert of the same name.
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
}
