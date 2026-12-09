namespace MDMS.Application.Exceptions;

public sealed class ConflictException(string message = "The resource was modified by another request.")
    : AppException(409, "Conflict", message);
