using MDMS.Application.DTOs.Auth;

namespace MDMS.Application.Abstractions;

/// <summary>
/// Handles authentication, password reset, and account-setup email workflows.
/// </summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task SendAccountSetupEmailAsync(Guid userId, CancellationToken cancellationToken = default);
}
