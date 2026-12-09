namespace MDMS.Application.DTOs;

public sealed record LoginRequest(string Email,string Password);
public sealed record LoginResponse(string AccessToken,DateTime ExpiresAtUtc);
public sealed record CustomerWriteRequest(string FullName,string Email,string Password,string? Phone,Guid? ZoneId);
public sealed record CustomerDto(Guid Id,string FullName,string Email,Guid? ZoneId);
public sealed record MeterWriteRequest(string MeterNumber,Guid OwnerId,Guid? ZoneId,string Address,DateTime InstalledDate,string TariffCategory);
public sealed record MeterDto(Guid Id,string MeterNumber,Guid OwnerId,Guid ZoneId,string Address,string Status);
public sealed record ZoneDto(Guid Id,string Name,string Location);
public sealed record ZoneWriteRequest(string Name,string Location,string Pincode,string? Description);
public sealed record BillDto(Guid Id,string Month,decimal Amount,string Status);
