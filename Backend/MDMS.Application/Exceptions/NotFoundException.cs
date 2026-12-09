namespace MDMS.Application.Exceptions;

public sealed class NotFoundException(string message = "The requested resource was not found.")
    : AppException(404, "Not Found", message);
