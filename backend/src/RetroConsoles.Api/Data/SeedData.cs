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
}
