using System.Net;
using static RetroConsoles.Api.Tests.ProblemAssertions;
using static RetroConsoles.Api.Tests.TestData;

namespace RetroConsoles.Api.Tests;

// Errors raised by routing, before any controller runs, still use ProblemDetails.
[Collection(ApiCollection.Name)]
public class ErrorResponseApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData($"{ConsolesUrl}/abc")]
    [InlineData("/api/unknown")]
    public async Task Unmatched_route_returns_404_problem(string url)
    {
        var response = await _client.GetAsync(url);

        AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Unsupported_method_returns_405_problem()
    {
        var response = await _client.PatchAsync($"{ConsolesUrl}/1", content: null);

        AssertProblem(response, HttpStatusCode.MethodNotAllowed);
    }
}
