using System.Net.Http.Json;
using RetroConsoles.Api.Contracts;

namespace RetroConsoles.Api.Tests;

// Test-side request bodies, so `with` expressions can vary one field at a time.
public record ManufacturerBody(
    string Name,
    string Country,
    string HeadquartersCity,
    int FoundedYear,
    decimal Latitude,
    decimal Longitude);

public record ConsoleBody(string Name, int ManufacturerId, int ReleaseYear, long UnitsSold);

// Every test creates its own uniquely named data, so tests never depend on each other or on seed data.
public static class TestData
{
    public const string ManufacturersUrl = "/api/manufacturers";
    public const string ConsolesUrl = "/api/consoles";

    public static ManufacturerBody Manufacturer(int foundedYear = 1950) => new(
        Name: $"Test Manufacturer {Guid.NewGuid():N}",
        Country: "Japan",
        HeadquartersCity: "Kyoto",
        FoundedYear: foundedYear,
        Latitude: 35.0m,
        Longitude: 135.0m);

    public static ConsoleBody Console(int manufacturerId, int releaseYear = 1990) => new(
        Name: $"Test Console {Guid.NewGuid():N}",
        ManufacturerId: manufacturerId,
        ReleaseYear: releaseYear,
        UnitsSold: 1_000_000);

    public static async Task<ManufacturerDto> CreateManufacturerAsync(
        this HttpClient client, ManufacturerBody? body = null)
    {
        var response = await client.PostAsJsonAsync(ManufacturersUrl, body ?? Manufacturer());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ManufacturerDto>())!;
    }

    public static async Task<ConsoleDto> CreateConsoleAsync(this HttpClient client, ConsoleBody body)
    {
        var response = await client.PostAsJsonAsync(ConsolesUrl, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ConsoleDto>())!;
    }
}
