namespace MDMS.Application.Exceptions;

public sealed class ValidationException(string message) : Exception(message);
public sealed class NotFoundException(string message) : Exception(message);
public sealed class ForbiddenException(string message = "Access denied.") : Exception(message);
public sealed class ConflictException(string message) : Exception(message);
