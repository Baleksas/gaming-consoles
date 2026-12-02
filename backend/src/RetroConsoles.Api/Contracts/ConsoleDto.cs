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
    // Keep this as an expression so EF can translate the projection to SQL.
    public static readonly Expression<Func<Domain.Console, ConsoleDto>> Projection = console => new ConsoleDto(
        console.Id,
        console.Name,
        console.ManufacturerId,
        console.Manufacturer.Name,
        console.ReleaseYear,
        console.UnitsSold);
}
