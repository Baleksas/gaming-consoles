using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Contracts;

public record ManufacturerDto(
    int Id,
    string Name,
    string Country,
    string HeadquartersCity,
    int FoundedYear,
    decimal Latitude,
    decimal Longitude)
{
    public static ManufacturerDto From(Manufacturer manufacturer) => new(
        manufacturer.Id,
        manufacturer.Name,
        manufacturer.Country,
        manufacturer.HeadquartersCity,
        manufacturer.FoundedYear,
        manufacturer.Latitude,
        manufacturer.Longitude);
}
