using System.Net;
using System.Net.Http.Json;
using RetroConsoles.Api.Contracts;
using static RetroConsoles.Api.Tests.ProblemAssertions;
using static RetroConsoles.Api.Tests.TestData;

namespace RetroConsoles.Api.Tests;

[Collection(ApiCollection.Name)]
public class ConsolesApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_returns_201_with_manufacturer_name_and_location()
    {
        var manufacturer = await _client.CreateManufacturerAsync();
        var request = Console(manufacturer.Id);

        var response = await _client.PostAsJsonAsync(ConsolesUrl, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<ConsoleDto>(response.Headers.Location);
        Assert.Equal(request.Name, fetched!.Name);
        Assert.Equal(manufacturer.Name, fetched.ManufacturerName);
        Assert.Equal(request.UnitsSold, fetched.UnitsSold);
    }

    [Fact]
    public async Task Release_year_before_manufacturer_founded_returns_400_keyed_by_field()
    {
        var manufacturer = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1980));

        var response = await _client.PostAsJsonAsync(ConsolesUrl, Console(manufacturer.Id, releaseYear: 1979));

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["releaseYear"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Release_year_equal_to_founded_year_is_allowed()
    {
        var manufacturer = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1980));

        var response = await _client.PostAsJsonAsync(ConsolesUrl, Console(manufacturer.Id, releaseYear: 1980));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Release_year_in_the_future_returns_400_keyed_by_field()
    {
        var manufacturer = await _client.CreateManufacturerAsync();

        var response = await _client.PostAsJsonAsync(
            ConsolesUrl, Console(manufacturer.Id, releaseYear: DateTime.UtcNow.Year + 1));

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["releaseYear"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Negative_units_sold_returns_400_keyed_by_field()
    {
        var manufacturer = await _client.CreateManufacturerAsync();

        var response = await _client.PostAsJsonAsync(ConsolesUrl, Console(manufacturer.Id) with { UnitsSold = -1 });

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["unitsSold"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Unknown_manufacturer_returns_400_keyed_by_field()
    {
        var response = await _client.PostAsJsonAsync(ConsolesUrl, Console(manufacturerId: 999999));

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["manufacturerId"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Duplicate_name_is_409_for_the_same_manufacturer_but_allowed_for_another()
    {
        var first = await _client.CreateManufacturerAsync();
        var second = await _client.CreateManufacturerAsync();
        var original = Console(first.Id);
        await _client.CreateConsoleAsync(original);

        var sameManufacturer = await _client.PostAsJsonAsync(
            ConsolesUrl, original with { Name = $" {original.Name.ToUpperInvariant()} " });
        var otherManufacturer = await _client.PostAsJsonAsync(
            ConsolesUrl, original with { ManufacturerId = second.Id });

        await AssertConflict(sameManufacturer);
        Assert.Equal(HttpStatusCode.Created, otherManufacturer.StatusCode);
    }

    [Fact]
    public async Task Moving_to_another_manufacturer_revalidates_release_year()
    {
        var older = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1950));
        var newer = await _client.CreateManufacturerAsync(Manufacturer(foundedYear: 1990));
        var request = Console(older.Id, releaseYear: 1980);
        var console = await _client.CreateConsoleAsync(request);

        var response = await _client.PutAsJsonAsync(
            $"{ConsolesUrl}/{console.Id}", request with { ManufacturerId = newer.Id });

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["releaseYear"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Update_moves_console_to_another_manufacturer_and_returns_204()
    {
        var first = await _client.CreateManufacturerAsync();
        var second = await _client.CreateManufacturerAsync();
        var request = Console(first.Id);
        var console = await _client.CreateConsoleAsync(request);

        var response = await _client.PutAsJsonAsync(
            $"{ConsolesUrl}/{console.Id}", request with { ManufacturerId = second.Id, UnitsSold = 5 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<ConsoleDto>($"{ConsolesUrl}/{console.Id}");
        Assert.Equal(second.Name, fetched!.ManufacturerName);
        Assert.Equal(5, fetched.UnitsSold);
    }

    [Fact]
    public async Task Delete_returns_204_and_then_the_manufacturer_can_be_deleted()
    {
        var manufacturer = await _client.CreateManufacturerAsync();
        var console = await _client.CreateConsoleAsync(Console(manufacturer.Id));

        var deleteConsole = await _client.DeleteAsync($"{ConsolesUrl}/{console.Id}");
        var deleteManufacturer = await _client.DeleteAsync($"{ManufacturersUrl}/{manufacturer.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteConsole.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteManufacturer.StatusCode);
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem_for_get_update_and_delete()
    {
        var manufacturer = await _client.CreateManufacturerAsync();
        const string missing = $"{ConsolesUrl}/999999";

        var responses = new[]
        {
            await _client.GetAsync(missing),
            await _client.PutAsJsonAsync(missing, Console(manufacturer.Id)),
            await _client.DeleteAsync(missing),
        };

        Assert.All(responses, response => AssertProblem(response, HttpStatusCode.NotFound));
    }
}
