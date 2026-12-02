using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace RetroConsoles.Api.Errors;

// Maps domain exceptions to ProblemDetails. Anything else falls through to the default
// handler, which returns a generic 500 ProblemDetails without exception details.
public class DomainExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IOptions<JsonOptions> jsonOptions) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            NotFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found.",
                Detail = exception.Message,
            },
            ConflictException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The request conflicts with existing data.",
                Detail = exception.Message,
            },
            // Same shape and key naming as [ApiController] model validation errors,
            // so clients handle one format.
            DomainValidationException validation => new ValidationProblemDetails(
                new Dictionary<string, string[]> { [JsonName(validation.Field)] = [validation.Message] })
            {
                Status = StatusCodes.Status400BadRequest,
            },
            _ => null,
        };

        if (problem is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    // Services name fields with nameof (C# names); clients see the JSON names.
    private string JsonName(string propertyName) =>
        jsonOptions.Value.JsonSerializerOptions.PropertyNamingPolicy?.ConvertName(propertyName) ?? propertyName;
}
