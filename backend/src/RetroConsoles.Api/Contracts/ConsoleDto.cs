using System.Linq.Expressions;

namespace RetroConsoles.Api.Contracts;

public record ConsoleDto(
    int Id,
    string Name,
    int ManufacturerId,
    string ManufacturerName,
    int ReleaseYear,
    long UnitsSold)
{
    // Translated to SQL, so the manufacturer name comes from a join rather than a second query.
    public static readonly Expression<Func<Domain.Console, ConsoleDto>> Projection = console => new ConsoleDto(
        console.Id,
        console.Name,
        console.ManufacturerId,
        console.Manufacturer.Name,
        console.ReleaseYear,
        console.UnitsSold);
}
