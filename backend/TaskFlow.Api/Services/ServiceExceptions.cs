namespace TaskFlow.Api.Services;

/// <summary>Thrown when a request fails validation. Mapped to HTTP 400 by the controllers.</summary>
public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}
