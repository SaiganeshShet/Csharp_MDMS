using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Auth;

public sealed record AuthenticatedUserDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    Guid? ZoneId);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    AuthenticatedUserDto User);
