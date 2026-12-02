using System.Net;
using System.Net.Http.Json;
using RetroConsoles.Api.Contracts;
using static RetroConsoles.Api.Tests.ProblemAssertions;
using static RetroConsoles.Api.Tests.TestData;

namespace RetroConsoles.Api.Tests;

[Collection(ApiCollection.Name)]
public class ManufacturersApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_returns_201_with_location_of_the_new_manufacturer()
    {
        var request = Manufacturer();

        var response = await _client.PostAsJsonAsync(ManufacturersUrl, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ManufacturerDto>();
        var fetched = await _client.GetFromJsonAsync<ManufacturerDto>(response.Headers.Location);
        Assert.Equal(created, fetched);
        Assert.Equal(request.Name, fetched!.Name);
    }

    [Fact]
    public async Task Create_with_invalid_fields_returns_400_keyed_by_field()
    {
        var request = new
        {
            Name = "   ",
            Country = "Japan",
            HeadquartersCity = "Kyoto",
            Latitude = 91m,
            Longitude = 0m,
        };

        var response = await _client.PostAsJsonAsync(ManufacturersUrl, request);

        var problem = await AssertValidationProblem(response);
        Assert.Contains("name", problem.Errors.Keys);
        Assert.Contains("foundedYear", problem.Errors.Keys);
        Assert.Contains("latitude", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_with_future_founded_year_returns_400_keyed_by_field()
    {
        var request = Manufacturer() with { FoundedYear = DateTime.UtcNow.Year + 1 };

        var response = await _client.PostAsJsonAsync(ManufacturersUrl, request);

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["foundedYear"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_with_duplicate_name_ignoring_case_and_spaces_returns_409()
    {
        var original = Manufacturer();
        await _client.CreateManufacturerAsync(original);

        var duplicate = original with { Name = $"  {original.Name.ToUpperInvariant()}  " };
        var response = await _client.PostAsJsonAsync(ManufacturersUrl, duplicate);

        await AssertConflict(response);
    }

    [Fact]
    public async Task Update_replaces_fields_and_returns_204()
    {
        var created = await _client.CreateManufacturerAsync();
        var update = Manufacturer() with { Country = "Germany", FoundedYear = 1990 };

        var response = await _client.PutAsJsonAsync($"{ManufacturersUrl}/{created.Id}", update);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<ManufacturerDto>($"{ManufacturersUrl}/{created.Id}");
        Assert.Equal(update.Name, fetched!.Name);
        Assert.Equal("Germany", fetched.Country);
        Assert.Equal(1990, fetched.FoundedYear);
    }

    [Fact]
    public async Task Update_keeping_its_own_name_is_not_a_conflict()
    {
        var request = Manufacturer();
        var created = await _client.CreateManufacturerAsync(request);

        var response = await _client.PutAsJsonAsync(
            $"{ManufacturersUrl}/{created.Id}", request with { Country = "France" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Update_founded_year_after_an_existing_console_release_returns_409()
    {
        var request = Manufacturer(foundedYear: 1950);
        var manufacturer = await _client.CreateManufacturerAsync(request);
        await _client.CreateConsoleAsync(Console(manufacturer.Id, releaseYear: 1980));

        var tooLate = await _client.PutAsJsonAsync(
            $"{ManufacturersUrl}/{manufacturer.Id}", request with { FoundedYear = 1981 });
        var stillValid = await _client.PutAsJsonAsync(
            $"{ManufacturersUrl}/{manufacturer.Id}", request with { FoundedYear = 1980 });

        await AssertConflict(tooLate);
        Assert.Equal(HttpStatusCode.NoContent, stillValid.StatusCode);
    }

    [Fact]
    public async Task Delete_returns_204_and_the_manufacturer_is_gone()
    {
        var created = await _client.CreateManufacturerAsync();

        var response = await _client.DeleteAsync($"{ManufacturersUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound, (await _client.GetAsync($"{ManufacturersUrl}/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_with_consoles_returns_409_and_keeps_the_manufacturer()
    {
        var manufacturer = await _client.CreateManufacturerAsync();
        await _client.CreateConsoleAsync(Console(manufacturer.Id));

        var response = await _client.DeleteAsync($"{ManufacturersUrl}/{manufacturer.Id}");

        var problem = await AssertConflict(response);
        Assert.Contains("1 console(s)", problem.Detail);
        Assert.Equal(
            HttpStatusCode.OK, (await _client.GetAsync($"{ManufacturersUrl}/{manufacturer.Id}")).StatusCode);
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem_for_get_update_and_delete()
    {
        const string missing = $"{ManufacturersUrl}/999999";

        var responses = new[]
        {
            await _client.GetAsync(missing),
            await _client.PutAsJsonAsync(missing, Manufacturer()),
            await _client.DeleteAsync(missing),
        };

        Assert.All(responses, response => AssertProblem(response, HttpStatusCode.NotFound));
    }
}
