using System.Linq.Expressions;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Contracts;

public record MapManufacturerDto(
    int Id,
    string Name,
    string Country,
    string HeadquartersCity,
    int FoundedYear,
    decimal Latitude,
    decimal Longitude,
    int ConsoleCount)
{
    // The count becomes a COUNT subquery in the same SQL statement, so there is no N+1.
    public static readonly Expression<Func<Manufacturer, MapManufacturerDto>> Projection = m => new MapManufacturerDto(
        m.Id,
        m.Name,
        m.Country,
        m.HeadquartersCity,
        m.FoundedYear,
        m.Latitude,
        m.Longitude,
        m.Consoles.Count());
}
