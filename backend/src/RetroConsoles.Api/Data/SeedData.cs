using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Data;

// Applied through HasData, so it lives in migrations with fixed IDs.
public static class SeedData
{
    public static readonly Manufacturer[] Manufacturers =
    [
        new() { Id = 1, Name = "Nintendo" },
        new() { Id = 2, Name = "Sega" },
        new() { Id = 3, Name = "Sony" },
        new() { Id = 4, Name = "Atari" },
    ];
}
