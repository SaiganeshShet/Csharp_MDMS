namespace MDMS.Application.Exceptions;

public sealed class UnauthenticatedException(string message = "Authentication is required.")
    : AppException(401, "Unauthorized", message);
