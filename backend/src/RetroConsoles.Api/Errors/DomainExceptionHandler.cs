using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace RetroConsoles.Api.Errors;

// Maps domain exceptions; unhandled exceptions become generic 500 ProblemDetails.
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
            // Match automatic validation errors.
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

    // Convert service field names to the JSON naming convention.
    private string JsonName(string propertyName) =>
        jsonOptions.Value.JsonSerializerOptions.PropertyNamingPolicy?.ConvertName(propertyName) ?? propertyName;
}
