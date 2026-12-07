namespace MDMS.Application.Exceptions;

public sealed class ValidationException : AppException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(400, "Bad Request", message)
    {
        Errors = errors is null
            ? new Dictionary<string, string[]>()
            : new Dictionary<string, string[]>(errors);
    }
}
