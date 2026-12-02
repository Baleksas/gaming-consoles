using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace RetroConsoles.Api.Tests;

public static class ProblemAssertions
{
    public static async Task<ValidationProblemDetails> AssertValidationProblem(HttpResponseMessage response)
    {
        AssertProblem(response, HttpStatusCode.BadRequest);
        return (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!;
    }

    public static async Task<ProblemDetails> AssertConflict(HttpResponseMessage response)
    {
        AssertProblem(response, HttpStatusCode.Conflict);
        return (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
    }

    public static void AssertProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
