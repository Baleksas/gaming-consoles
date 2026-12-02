using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Data;

// Applied through HasData, so it lives in migrations with fixed IDs.
// Coordinates are approximate headquarters locations.
public static class SeedData
{
    public static readonly Manufacturer[] Manufacturers =
    [
        new()
        {
            Id = 1, Name = "Nintendo", Country = "Japan", HeadquartersCity = "Kyoto",
            FoundedYear = 1889, Latitude = 34.969700m, Longitude = 135.755600m,
        },
        new()
        {
            Id = 2, Name = "Sega", Country = "Japan", HeadquartersCity = "Tokyo",
            FoundedYear = 1960, Latitude = 35.629800m, Longitude = 139.778700m,
        },
        new()
        {
            Id = 3, Name = "Sony", Country = "Japan", HeadquartersCity = "Tokyo",
            FoundedYear = 1946, Latitude = 35.619500m, Longitude = 139.743200m,
        },
        new()
        {
            Id = 4, Name = "Atari", Country = "United States", HeadquartersCity = "Sunnyvale",
            FoundedYear = 1972, Latitude = 37.368800m, Longitude = -122.036300m,
        },
    ];

    // Release year = first release in any region. Units sold are rounded published figures.
    public static readonly Domain.Console[] Consoles =
    [
        new() { Id = 1, ManufacturerId = 1, Name = "NES", ReleaseYear = 1983, UnitsSold = 61_910_000 },
        new() { Id = 2, ManufacturerId = 1, Name = "SNES", ReleaseYear = 1990, UnitsSold = 49_100_000 },
        new() { Id = 3, ManufacturerId = 2, Name = "Mega Drive", ReleaseYear = 1988, UnitsSold = 30_750_000 },
        new() { Id = 4, ManufacturerId = 2, Name = "Dreamcast", ReleaseYear = 1998, UnitsSold = 9_130_000 },
        new() { Id = 5, ManufacturerId = 3, Name = "PlayStation", ReleaseYear = 1994, UnitsSold = 102_490_000 },
        new() { Id = 6, ManufacturerId = 4, Name = "Atari 2600", ReleaseYear = 1977, UnitsSold = 30_000_000 },
    ];
}
