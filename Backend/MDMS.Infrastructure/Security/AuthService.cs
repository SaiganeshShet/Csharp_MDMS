using System.Net;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Auth;
using MDMS.Application.Exceptions;
using MDMS.Application.Options;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MDMS.Infrastructure.Security;

/// <summary>
/// Implements Identity-backed authentication, password reset, and account setup email workflows.
/// </summary>
public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IEmailSender emailSender,
    IOptions<FrontendOptions> frontendOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private const string GenericForgotPasswordMessage =
        "If an account with that email exists, a password reset link has been sent.";

    private readonly FrontendOptions _frontendOptions = frontendOptions.Value;

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            throw new UnauthenticatedException("Invalid email or password.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            throw new UnauthenticatedException("Invalid email or password.");
        }

        if (user.Status == UserStatus.Deactivated)
        {
            logger.LogWarning("Rejected login attempt for deactivated user {UserId}.", user.Id);
            throw new ForbiddenException("Account is deactivated.");
        }

        var tokenResult = jwtTokenGenerator.GenerateToken(user);

        logger.LogInformation("Issued JWT for user {UserId} with role {Role}.", user.Id, user.Role);

        return new LoginResponse(
            tokenResult.AccessToken,
            tokenResult.ExpiresAtUtc,
            new AuthenticatedUserDto(
                user.Id,
                user.Email ?? normalizedEmail,
                user.FullName,
                user.Role,
                user.ZoneId));
    }

    public async Task<MessageResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null &&
            user.Status == UserStatus.Active &&
            !string.IsNullOrWhiteSpace(user.Email))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetUrl = BuildActionUrl("Account/ResetPassword", user.Email, token);
            var body = $"""
                <p>Hello {WebUtility.HtmlEncode(user.FullName)},</p>
                <p>You requested a password reset for your MDMS account. Click the link below to set a new password:</p>
                <p><a href="{WebUtility.HtmlEncode(resetUrl)}">Reset Password</a></p>
                <p>If you did not request this, you can safely ignore this email.</p>
                """;

            await emailSender.SendAsync(user.Email, "MDMS Password Reset", body, cancellationToken);
            logger.LogInformation("Dispatched password reset email for user {UserId}.", user.Id);
        }

        return new MessageResponse(GenericForgotPasswordMessage);
    }

    public async Task<MessageResponse> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.Status == UserStatus.Deactivated)
        {
            throw new ValidationException("Invalid or expired password reset token.");
        }

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code.Contains("Password", StringComparison.OrdinalIgnoreCase) ? "NewPassword" : "Token")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            throw new ValidationException("Password reset failed.", errors);
        }

        logger.LogInformation("Completed password reset for user {UserId}.", user.Id);
        return new MessageResponse("Password has been reset successfully.");
    }

    public async Task SendAccountSetupEmailAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User was not found.");

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new ValidationException("User does not have a valid email address.");
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var setupUrl = BuildActionUrl("Account/ResetPassword", user.Email, token, mode: "setup");
        var body = $"""
            <p>Hello {WebUtility.HtmlEncode(user.FullName)},</p>
            <p>An MDMS account has been created for you. Click the link below to set your password and activate access:</p>
            <p><a href="{WebUtility.HtmlEncode(setupUrl)}">Complete Account Setup</a></p>
            <p>This link can only be used once.</p>
            """;

        await emailSender.SendAsync(user.Email, "MDMS Account Setup", body, cancellationToken);
        logger.LogInformation("Dispatched account setup email for user {UserId}.", user.Id);
    }

    private string BuildActionUrl(string relativePath, string email, string token, string? mode = null)
    {
        var baseUrl = string.IsNullOrWhiteSpace(_frontendOptions.BaseUrl)
            ? "https://localhost:7002"
            : _frontendOptions.BaseUrl.TrimEnd('/');

        var encodedEmail = Uri.EscapeDataString(email);
        var encodedToken = Uri.EscapeDataString(token);
        var url = $"{baseUrl}/{relativePath}?email={encodedEmail}&token={encodedToken}";
        return string.IsNullOrWhiteSpace(mode) ? url : $"{url}&mode={Uri.EscapeDataString(mode)}";
    }
}
