using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using RetroConsoles.Api.Contracts;

namespace RetroConsoles.Api.Tests;

[Collection(ApiCollection.Name)]
public class ManufacturersApiTests(ApiFactory factory)
{
    private const string Url = "/api/manufacturers";
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_returns_201_with_location_of_the_new_manufacturer()
    {
        var request = ValidRequest();

        var response = await _client.PostAsJsonAsync(Url, request);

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

        var response = await _client.PostAsJsonAsync(Url, request);

        var problem = await AssertValidationProblem(response);
        Assert.Contains("Name", problem.Errors.Keys);
        Assert.Contains("FoundedYear", problem.Errors.Keys);
        Assert.Contains("Latitude", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_with_future_founded_year_returns_400_keyed_by_field()
    {
        var request = ValidRequest() with { FoundedYear = DateTime.UtcNow.Year + 1 };

        var response = await _client.PostAsJsonAsync(Url, request);

        var problem = await AssertValidationProblem(response);
        Assert.Equal(["FoundedYear"], problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_with_duplicate_name_ignoring_case_and_spaces_returns_409()
    {
        var original = ValidRequest();
        (await _client.PostAsJsonAsync(Url, original)).EnsureSuccessStatusCode();

        var duplicate = original with { Name = $"  {original.Name.ToUpperInvariant()}  " };
        var response = await _client.PostAsJsonAsync(Url, duplicate);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Update_replaces_fields_and_returns_204()
    {
        var created = await CreateAsync(ValidRequest());
        var update = ValidRequest() with { Country = "Germany", FoundedYear = 1990 };

        var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", update);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<ManufacturerDto>($"{Url}/{created.Id}");
        Assert.Equal(update.Name, fetched!.Name);
        Assert.Equal("Germany", fetched.Country);
        Assert.Equal(1990, fetched.FoundedYear);
    }

    [Fact]
    public async Task Update_keeping_its_own_name_is_not_a_conflict()
    {
        var request = ValidRequest();
        var created = await CreateAsync(request);

        var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", request with { Country = "France" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_returns_204_and_the_manufacturer_is_gone()
    {
        var created = await CreateAsync(ValidRequest());

        var response = await _client.DeleteAsync($"{Url}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem_for_get_update_and_delete()
    {
        const string missing = $"{Url}/999999";

        var responses = new[]
        {
            await _client.GetAsync(missing),
            await _client.PutAsJsonAsync(missing, ValidRequest()),
            await _client.DeleteAsync(missing),
        };

        Assert.All(responses, response =>
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        });
    }

    private static Request ValidRequest() => new(
        Name: $"Test Manufacturer {Guid.NewGuid():N}",
        Country: "Japan",
        HeadquartersCity: "Kyoto",
        FoundedYear: 1950,
        Latitude: 35.0m,
        Longitude: 135.0m);

    private async Task<ManufacturerDto> CreateAsync(Request request)
    {
        var response = await _client.PostAsJsonAsync(Url, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ManufacturerDto>())!;
    }

    private static async Task<ValidationProblemDetails> AssertValidationProblem(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!;
    }

    // Test-side copy of the request body, so `with` expressions can vary one field at a time.
    private record Request(
        string Name,
        string Country,
        string HeadquartersCity,
        int FoundedYear,
        decimal Latitude,
        decimal Longitude);
}
