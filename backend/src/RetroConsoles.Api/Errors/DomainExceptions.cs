namespace RetroConsoles.Api.Errors;

// Thrown by services; translated to ProblemDetails by DomainExceptionHandler.

/// <summary>404: the resource identified by the URL does not exist.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>409: the request is valid on its own but conflicts with existing data.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>400: a business rule failed for a specific request field.</summary>
public class DomainValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
