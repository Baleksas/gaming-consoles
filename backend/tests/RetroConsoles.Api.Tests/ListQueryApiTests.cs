using System.Net.Http.Json;
using RetroConsoles.Api.Contracts;
using static RetroConsoles.Api.Tests.ProblemAssertions;
using static RetroConsoles.Api.Tests.TestData;

namespace RetroConsoles.Api.Tests;

// Each test searches or filters on data it created, so seed and other tests' rows never match.
[Collection(ApiCollection.Name)]
public class ListQueryApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string Token() => Guid.NewGuid().ToString("N");

    [Fact]
    public async Task Console_search_matches_name_case_insensitively_and_trims()
    {
        var token = Token();
        var manufacturer = await _client.CreateManufacturerAsync();
        var match = await _client.CreateConsoleAsync(Console(manufacturer.Id) with { Name = $"Alpha {token}" });
        await _client.CreateConsoleAsync(Console(manufacturer.Id));

        var result = await _client.GetFromJsonAsync<ConsoleDto[]>(
            $"{ConsolesUrl}?search=%20{token.ToUpperInvariant()}%20");

        Assert.Equal([match.Id], result!.Select(c => c.Id));
    }

    [Fact]
    public async Task Console_search_treats_like_wildcards_literally()
    {
        var token = Token();
        var manufacturer = await _client.CreateManufacturerAsync();
        var underscore = await _client.CreateConsoleAsync(Console(manufacturer.Id) with { Name = $"{token}_x" });
        await _client.CreateConsoleAsync(Console(manufacturer.Id) with { Name = $"{token}ax" });

        var result = await _client.GetFromJsonAsync<ConsoleDto[]>($"{ConsolesUrl}?search={token}_");

        Assert.Equal([underscore.Id], result!.Select(c => c.Id));
    }

    [Fact]
    public async Task Consoles_filter_by_manufacturer_and_sort_descending()
    {
        var manufacturer = await _client.CreateManufacturerAsync();
        var older = await _client.CreateConsoleAsync(Console(manufacturer.Id, releaseYear: 1980));
        var newer = await _client.CreateConsoleAsync(Console(manufacturer.Id, releaseYear: 1995));
        var middle = await _client.CreateConsoleAsync(Console(manufacturer.Id, releaseYear: 1990));

        var result = await _client.GetFromJsonAsync<ConsoleDto[]>(
            $"{ConsolesUrl}?manufacturerId={manufacturer.Id}&sort=releaseYear&dir=desc");

        Assert.Equal([newer.Id, middle.Id, older.Id], result!.Select(c => c.Id));
    }

    [Fact]
    public async Task Consoles_sort_by_manufacturer_name()
    {
        var token = Token();
        var b = await _client.CreateManufacturerAsync(Manufacturer() with { Name = $"B {token}" });
        var a = await _client.CreateManufacturerAsync(Manufacturer() with { Name = $"A {token}" });
        var ofB = await _client.CreateConsoleAsync(Console(b.Id) with { Name = $"Console {token} 1" });
        var ofA = await _client.CreateConsoleAsync(Console(a.Id) with { Name = $"Console {token} 2" });

        var result = await _client.GetFromJsonAsync<ConsoleDto[]>(
            $"{ConsolesUrl}?search={token}&sort=manufacturerName");

        Assert.Equal([ofA.Id, ofB.Id], result!.Select(c => c.Id));
    }

    [Fact]
    public async Task Manufacturer_search_matches_name_country_or_city()
    {
        var token = Token();
        var byName = await _client.CreateManufacturerAsync(Manufacturer() with { Name = $"Name {token}" });
        var byCountry = await _client.CreateManufacturerAsync(Manufacturer() with { Country = $"Country {token}" });
        var byCity = await _client.CreateManufacturerAsync(Manufacturer() with { HeadquartersCity = $"City {token}" });

        var result = await _client.GetFromJsonAsync<ManufacturerDto[]>(
            $"{ManufacturersUrl}?search={token}&sort=foundedYear");

        Assert.Equivalent(new[] { byName.Id, byCountry.Id, byCity.Id }, result!.Select(m => m.Id));
    }

    [Fact]
    public async Task Manufacturers_sort_by_founded_year_descending()
    {
        var token = Token();
        var older = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1900) with { Name = $"{token} 1" });
        var newer = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1990) with { Name = $"{token} 2" });

        var result = await _client.GetFromJsonAsync<ManufacturerDto[]>(
            $"{ManufacturersUrl}?search={token}&sort=foundedYear&dir=desc");

        Assert.Equal([newer.Id, older.Id], result!.Select(m => m.Id));
    }

    [Theory]
    [InlineData(ConsolesUrl + "?sort=notAColumn", "sort")]
    [InlineData(ConsolesUrl + "?sort=Name", "sort")]
    [InlineData(ConsolesUrl + "?dir=up", "dir")]
    [InlineData(ConsolesUrl + "?manufacturerId=abc", "manufacturerId")]
    [InlineData(ManufacturersUrl + "?sort=releaseYear", "sort")]
    public async Task Invalid_list_query_returns_400_keyed_by_parameter(string url, string field)
    {
        var problem = await AssertValidationProblem(await _client.GetAsync(url));

        Assert.Equal([field], problem.Errors.Keys);
    }

    [Fact]
    public async Task Search_longer_than_limit_returns_400()
    {
        var url = $"{ManufacturersUrl}?search={new string('a', ListQuery.SearchMaxLength + 1)}";

        var problem = await AssertValidationProblem(await _client.GetAsync(url));

        Assert.Equal(["search"], problem.Errors.Keys);
    }
}
