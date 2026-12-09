namespace MDMS.Application.Exceptions;

public sealed class ForbiddenException(string message = "You do not have permission to access this resource.")
    : AppException(403, "Forbidden", message);
