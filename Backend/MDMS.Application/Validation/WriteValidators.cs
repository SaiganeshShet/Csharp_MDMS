using FluentValidation;
using MDMS.Application.DTOs.Writes;

namespace MDMS.Application.Validation;

public sealed class ZoneWriteValidator : AbstractValidator<ZoneWrite>
{
    public ZoneWriteValidator(){RuleFor(x=>x.Name).NotEmpty().MaximumLength(150);RuleFor(x=>x.Location).NotEmpty().MaximumLength(250);RuleFor(x=>x.Pincode).NotEmpty().MaximumLength(20);RuleFor(x=>x.AdminName).NotEmpty().MaximumLength(150);RuleFor(x=>x.AdminEmail).NotEmpty().EmailAddress();}
}
public sealed class CustomerWriteValidator : AbstractValidator<CustomerWrite>
{
    public CustomerWriteValidator(){RuleFor(x=>x.FullName).NotEmpty().MaximumLength(150);RuleFor(x=>x.Email).NotEmpty().EmailAddress();RuleFor(x=>x.Phone).MaximumLength(30);}
}
public sealed class MeterWriteValidator : AbstractValidator<MeterWrite>
{
    public MeterWriteValidator(){RuleFor(x=>x.MeterNumber).NotEmpty().MaximumLength(64);RuleFor(x=>x.OwnerId).NotEmpty();RuleFor(x=>x.ZoneId).NotEmpty();RuleFor(x=>x.TariffCategory).NotEmpty().MaximumLength(64);RuleFor(x=>x.Address).NotEmpty().MaximumLength(300);}
}
public sealed class UserWriteValidator : AbstractValidator<UserWrite>
{
    public UserWriteValidator(){RuleFor(x=>x.FullName).NotEmpty().MaximumLength(150);RuleFor(x=>x.Phone).MaximumLength(30);RuleFor(x=>x.Role).IsInEnum();RuleFor(x=>x.Status).IsInEnum();}
}
public sealed class ZoneSettingsWriteValidator : AbstractValidator<ZoneSettingsWrite>
{
    public ZoneSettingsWriteValidator(){RuleFor(x=>x.HighConsumptionThresholdKwh).GreaterThan(0);RuleFor(x=>x.LowConsumptionThresholdKwh).GreaterThanOrEqualTo(0);RuleFor(x=>x.AbnormalReadingFrequencyPerDay).GreaterThan(0);RuleFor(x=>x.InactiveMeterDays).GreaterThan(0);}
}
public sealed class EnterpriseSettingsWriteValidator : AbstractValidator<EnterpriseSettingsWrite>
{
    public EnterpriseSettingsWriteValidator(){RuleFor(x=>x.DataRetentionDays).GreaterThan(0);RuleFor(x=>x.AutoLogoutMinutes).GreaterThan(0);RuleFor(x=>x.AuditRetentionDays).GreaterThan(0);RuleFor(x=>x.TimeZone).NotEmpty().MaximumLength(100);RuleFor(x=>x.DefaultLanguage).NotEmpty().MaximumLength(20);RuleFor(x=>x.Currency).NotEmpty().MaximumLength(10);}
}
public sealed class ProfileWriteValidator : AbstractValidator<ProfileWrite>
{
    public ProfileWriteValidator(){RuleFor(x=>x.FullName).NotEmpty().MaximumLength(150);RuleFor(x=>x.Phone).MaximumLength(30);}
}
public sealed class ChangePasswordWriteValidator : AbstractValidator<ChangePasswordWrite>
{
    public ChangePasswordWriteValidator(){RuleFor(x=>x.CurrentPassword).NotEmpty();RuleFor(x=>x.NewPassword).NotEmpty().MinimumLength(8);}
}
