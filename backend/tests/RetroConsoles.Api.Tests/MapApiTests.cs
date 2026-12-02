using System.Net.Http.Json;
using RetroConsoles.Api.Contracts;
using static RetroConsoles.Api.Tests.TestData;

namespace RetroConsoles.Api.Tests;

[Collection(ApiCollection.Name)]
public class MapApiTests(ApiFactory factory)
{
    private const string MapUrl = "/api/map/manufacturers";
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Returns_each_manufacturer_with_location_and_console_count()
    {
        var withConsoles = await _client.CreateManufacturerAsync();
        var withoutConsoles = await _client.CreateManufacturerAsync();
        await _client.CreateConsoleAsync(Console(withConsoles.Id));
        await _client.CreateConsoleAsync(Console(withConsoles.Id));

        var map = await _client.GetFromJsonAsync<MapManufacturerDto[]>(MapUrl);

        var marker = Assert.Single(map!, m => m.Id == withConsoles.Id);
        Assert.Equal(2, marker.ConsoleCount);
        Assert.Equal(withConsoles.Name, marker.Name);
        Assert.Equal(withConsoles.Latitude, marker.Latitude);
        Assert.Equal(withConsoles.Longitude, marker.Longitude);
        Assert.Equal(0, Assert.Single(map!, m => m.Id == withoutConsoles.Id).ConsoleCount);
    }

    [Fact]
    public async Task Count_follows_a_console_moved_to_another_manufacturer()
    {
        var from = await _client.CreateManufacturerAsync();
        var to = await _client.CreateManufacturerAsync();
        var console = await _client.CreateConsoleAsync(Console(from.Id));

        var response = await _client.PutAsJsonAsync($"{ConsolesUrl}/{console.Id}", Console(to.Id) with { Name = console.Name });
        response.EnsureSuccessStatusCode();

        var map = await _client.GetFromJsonAsync<MapManufacturerDto[]>(MapUrl);
        Assert.Equal(0, Assert.Single(map!, m => m.Id == from.Id).ConsoleCount);
        Assert.Equal(1, Assert.Single(map!, m => m.Id == to.Id).ConsoleCount);
    }
}
