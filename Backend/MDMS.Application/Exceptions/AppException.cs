namespace MDMS.Application.Exceptions;

/// <summary>
/// Base exception mapped to RFC 7807 ProblemDetails by the API exception handler.
/// </summary>
public abstract class AppException(int statusCode, string title, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}
