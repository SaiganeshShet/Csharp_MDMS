using Bogus;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MDMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Deterministic, idempotent Development database seeder using Bogus with a fixed seed.
/// </summary>
public sealed class MdmsDbSeeder
{
    private const int SeedValue = 20261208;
    private const string DefaultDevPassword = "MdmsDev@2026!";
    private static readonly DateTime AnchorUtc = new(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);

    private sealed record ZoneDefinition(
        string Name,
        string Location,
        string Pincode,
        string Description,
        decimal Latitude,
        decimal Longitude,
        string Code,
        string AdminEmail);

    private static readonly ZoneDefinition[] ZoneDefinitions =
    [
        new("Bengaluru Central", "Bengaluru, Karnataka", "560001", "Central Bengaluru commercial and residential distribution zone.", 12.971600m, 77.594600m, "BLR", "zone1@mdms.test"),
        new("Mumbai West", "Mumbai, Maharashtra", "400050", "Western suburbs high-density urban metering zone.", 19.059600m, 72.829500m, "MUM", "zone2@mdms.test"),
        new("Pune East", "Pune, Maharashtra", "411014", "Eastern IT corridor and residential feeder zone.", 18.567900m, 73.914300m, "PUN", "zone3@mdms.test"),
        new("Hyderabad South", "Hyderabad, Telangana", "500001", "Southern metropolitan residential and industrial zone.", 17.385000m, 78.486700m, "HYD", "zone4@mdms.test")
    ];

    public static async Task SeedDevelopmentDataAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<MdmsDbSeeder>>();

        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            logger.LogWarning("Skipping development seed: database is not reachable.");
            return;
        }

        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
        {
            logger.LogWarning("Skipping development seed: pending EF Core migrations exist. Run 'dotnet ef database update'.");
            return;
        }

        if (await dbContext.Zones.AnyAsync(cancellationToken) ||
            await dbContext.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Development database already seeded; skipping.");
            return;
        }

        var devPassword = configuration["Seed:DevPassword"];
        if (string.IsNullOrWhiteSpace(devPassword))
        {
            devPassword = DefaultDevPassword;
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            await EnsureRolesAsync(roleManager);

            var faker = new Faker("en_IND") { Random = new Randomizer(SeedValue) };

            var enterpriseAdmin = await CreateUserAsync(
                userManager,
                NextGuid(faker.Random),
                "enterprise@mdms.test",
                "Aarav Kulkarni",
                "+91-9820000001",
                UserRole.EnterpriseAdmin,
                null,
                UserStatus.Active,
                AnchorUtc.AddMonths(-14),
                devPassword);

            var zoneAdmins = new List<ApplicationUser>();
            var zones = new List<Zone>();
            for (var i = 0; i < ZoneDefinitions.Length; i++)
            {
                var def = ZoneDefinitions[i];
                var admin = await CreateUserAsync(
                    userManager,
                    NextGuid(faker.Random),
                    def.AdminEmail,
                    faker.Name.FullName(),
                    GenerateIndianPhone(faker.Random),
                    UserRole.ZoneAdmin,
                    null,
                    UserStatus.Active,
                    AnchorUtc.AddMonths(-13),
                    devPassword);

                var zone = new Zone
                {
                    Id = NextGuid(faker.Random),
                    Name = def.Name,
                    Location = def.Location,
                    Pincode = def.Pincode,
                    Description = def.Description,
                    Latitude = def.Latitude,
                    Longitude = def.Longitude,
                    AdminUserId = admin.Id,
                    Status = ZoneStatus.Active
                };

                zoneAdmins.Add(admin);
                zones.Add(zone);
            }

            dbContext.Zones.AddRange(zones);
            await dbContext.SaveChangesAsync(cancellationToken);

            for (var i = 0; i < zones.Count; i++)
            {
                zoneAdmins[i].ZoneId = zones[i].Id;
                var updateResult = await userManager.UpdateAsync(zoneAdmins[i]);
                EnsureIdentitySuccess(updateResult, $"updating zone admin {zoneAdmins[i].Email}");
            }

            var customers = await CreateCustomersAsync(userManager, faker, zones, devPassword);
            var meters = CreateMeters(faker, zones, customers);
            dbContext.Meters.AddRange(meters);

            var readings = CreateMeterReadings(faker, meters, customers[0]);
            dbContext.MeterReadings.AddRange(readings);

            var (bills, billDays) = CreateBillsAndDays(faker, customers, meters);
            dbContext.Bills.AddRange(bills);
            dbContext.BillDays.AddRange(billDays);

            var alerts = CreateAlerts(faker, zones, meters);
            dbContext.Alerts.AddRange(alerts);

            var allUsers = new List<ApplicationUser> { enterpriseAdmin };
            allUsers.AddRange(zoneAdmins);
            allUsers.AddRange(customers);

            var notifications = CreateNotifications(faker, enterpriseAdmin, zoneAdmins, customers, zones);
            dbContext.Notifications.AddRange(notifications);

            var auditLogs = CreateAuditLogs(faker, enterpriseAdmin, zoneAdmins, customers, zones, meters);
            dbContext.AuditLogs.AddRange(auditLogs);

            var zoneSettings = CreateZoneSettings(faker, zones);
            dbContext.ZoneSettings.AddRange(zoneSettings);

            var enterpriseSettings = new EnterpriseSettings
            {
                Id = NextGuid(faker.Random),
                DataRetentionDays = 365,
                AutoLogoutMinutes = 30,
                AuditRetentionDays = 730,
                TimeZone = "Asia/Kolkata",
                DefaultLanguage = "en-IN",
                Currency = "INR",
                DefaultEmailNotificationsEnabled = true,
                DefaultSmsNotificationsEnabled = false,
                DefaultInAppNotificationsEnabled = true,
                UpdatedUtc = AnchorUtc.AddDays(-15)
            };
            dbContext.EnterpriseSettings.Add(enterpriseSettings);

            var preferences = allUsers.Select((user, idx) => new UserNotificationPreference
            {
                Id = NextGuid(faker.Random),
                UserId = user.Id,
                EmailEnabled = true,
                SmsEnabled = idx % 3 == 0
            }).ToList();
            dbContext.UserNotificationPreferences.AddRange(preferences);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Seeded development MDMS data: {ZoneCount} zones, {UserCount} users, {MeterCount} meters, {BillCount} bills.",
                zones.Count,
                allUsers.Count,
                meters.Count,
                bills.Count);
        });
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var roleName in Enum.GetNames<UserRole>())
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                EnsureIdentitySuccess(result, $"creating role {roleName}");
            }
        }
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        Guid id,
        string email,
        string fullName,
        string phone,
        UserRole role,
        Guid? zoneId,
        UserStatus status,
        DateTime createdUtc,
        string password)
    {
        var user = new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Phone = phone,
            PhoneNumber = phone,
            Role = role,
            ZoneId = zoneId,
            Status = status,
            CreatedUtc = createdUtc
        };

        var createResult = await userManager.CreateAsync(user, password);
        EnsureIdentitySuccess(createResult, $"creating user {email}");

        var roleResult = await userManager.AddToRoleAsync(user, role.ToString());
        EnsureIdentitySuccess(roleResult, $"assigning role {role} to {email}");

        return user;
    }

    private static async Task<List<ApplicationUser>> CreateCustomersAsync(
        UserManager<ApplicationUser> userManager,
        Faker faker,
        List<Zone> zones,
        string devPassword)
    {
        var customers = new List<ApplicationUser>();
        var customerNumber = 1;

        for (var z = 0; z < zones.Count; z++)
        {
            var zone = zones[z];
            for (var c = 0; c < 12; c++)
            {
                var email = $"customer{customerNumber}@mdms.test";
                var status = customerNumber >= 47 ? UserStatus.Deactivated : UserStatus.Active;
                var createdUtc = AnchorUtc.AddMonths(-12).AddDays(-faker.Random.Int(1, 60));

                var customer = await CreateUserAsync(
                    userManager,
                    NextGuid(faker.Random),
                    email,
                    faker.Name.FullName(),
                    GenerateIndianPhone(faker.Random),
                    UserRole.EndUser,
                    zone.Id,
                    status,
                    createdUtc,
                    devPassword);

                customers.Add(customer);
                customerNumber++;
            }
        }

        return customers;
    }

    private static List<Meter> CreateMeters(
        Faker faker,
        List<Zone> zones,
        List<ApplicationUser> customers)
    {
        var meters = new List<Meter>();
        var tariffCategories = new[] { "Residential", "Commercial", "Industrial" };

        for (var z = 0; z < zones.Count; z++)
        {
            var zone = zones[z];
            var zoneDef = ZoneDefinitions[z];
            var zoneCustomers = customers.Skip(z * 12).Take(12).ToList();
            var zoneMeterSeq = 1;

            for (var c = 0; c < zoneCustomers.Count; c++)
            {
                var customer = zoneCustomers[c];
                var meterCount = c switch
                {
                    0 => 3,
                    1 or 2 or 3 => 2,
                    _ => 1
                };

                for (var m = 0; m < meterCount; m++)
                {
                    var isPrimaryDemoCustomer = z == 0 && c == 0;
                    var status = isPrimaryDemoCustomer
                        ? MeterStatus.Active
                        : zoneMeterSeq % 15 == 0
                            ? MeterStatus.Faulty
                            : zoneMeterSeq % 14 == 0
                                ? MeterStatus.Inactive
                                : MeterStatus.Active;

                    meters.Add(new Meter
                    {
                        Id = NextGuid(faker.Random),
                        MeterNumber = $"MTR-{zoneDef.Code}-{zoneMeterSeq:D4}",
                        OwnerId = customer.Id,
                        ZoneId = zone.Id,
                        Status = status,
                        InstalledDate = AnchorUtc.AddMonths(-12).AddDays(-faker.Random.Int(15, 180)),
                        TariffCategory = tariffCategories[(c + m) % tariffCategories.Length],
                        Address = $"{faker.Address.BuildingNumber()}, {faker.Address.StreetName()}, {zone.Location} - {zone.Pincode}"
                    });

                    zoneMeterSeq++;
                }
            }
        }

        return meters;
    }

    private static List<MeterReading> CreateMeterReadings(
        Faker faker,
        List<Meter> meters,
        ApplicationUser demoCustomer)
    {
        var readings = new List<MeterReading>();
        var startDate = new DateTime(2026, 1, 1, 23, 0, 0, DateTimeKind.Utc);
        var endDate = AnchorUtc.Date.AddHours(23);

        for (var i = 0; i < meters.Count; i++)
        {
            var meter = meters[i];
            var isDemoCustomerMeter = meter.OwnerId == demoCustomer.Id;
            var isDemoPrimaryMeter = isDemoCustomerMeter && i == 0;
            var cumulativeKwh = Math.Round(faker.Random.Decimal(1200m, 4500m), 4);
            MeterReading? latestReading = null;

            for (var dt = startDate; dt <= endDate; dt = dt.AddDays(1))
            {
                var daysRemaining = (endDate.Date - dt.Date).TotalDays;
                var includeDay = isDemoCustomerMeter || daysRemaining <= 30 || dt.Day % 5 == 1;
                if (!includeDay)
                {
                    continue;
                }

                var dailyIncrement = Math.Round(faker.Random.Decimal(6.5m, 24.5m), 4);
                cumulativeKwh += dailyIncrement;

                var reading = new MeterReading
                {
                    Id = NextGuid(faker.Random),
                    MeterId = meter.Id,
                    ValueKwh = cumulativeKwh,
                    Timestamp = dt,
                    Source = "DailyRollup",
                    Notes = isDemoCustomerMeter ? "Demo daily meter reading" : null
                };
                readings.Add(reading);
                latestReading = reading;

                // Add full 24-hour interval readings on two recent days for the demo primary meter.
                if (isDemoPrimaryMeter && (dt.Date == AnchorUtc.Date.AddDays(-1) || dt.Date == AnchorUtc.Date.AddDays(-2)))
                {
                    var hourlyBase = cumulativeKwh - dailyIncrement;
                    var hourlyStep = Math.Round(dailyIncrement / 24m, 4);

                    for (var hour = 0; hour < 23; hour++)
                    {
                        var hourValue = Math.Round(hourlyBase + hourlyStep * (hour + 1), 4);
                        var hourlyReading = new MeterReading
                        {
                            Id = NextGuid(faker.Random),
                            MeterId = meter.Id,
                            ValueKwh = hourValue,
                            Timestamp = dt.Date.AddHours(hour),
                            Source = "HourlyInterval",
                            Notes = "Demo hourly reading"
                        };
                        readings.Add(hourlyReading);
                    }
                }
            }

            if (latestReading is not null)
            {
                meter.LastReadingKwh = latestReading.ValueKwh;
                meter.LastReadingUtc = latestReading.Timestamp;
            }
        }

        return readings;
    }

    private static (List<Bill> Bills, List<BillDay> BillDays) CreateBillsAndDays(
        Faker faker,
        List<ApplicationUser> customers,
        List<Meter> meters)
    {
        var bills = new List<Bill>();
        var billDays = new List<BillDay>();
        var primaryMetersByOwner = meters
            .GroupBy(m => m.OwnerId)
            .ToDictionary(g => g.Key, g => g.First());

        const decimal ratePerKwh = 7.50m;

        for (var c = 0; c < customers.Count; c++)
        {
            var customer = customers[c];
            var meter = primaryMetersByOwner[customer.Id];
            var runningReading = Math.Round(faker.Random.Decimal(1500m, 3500m), 4);

            for (var monthOffset = 0; monthOffset < 12; monthOffset++)
            {
                var monthStart = new DateTime(2026, 1 + monthOffset, 1, 0, 0, 0, DateTimeKind.Utc);
                var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
                var activeDays = monthStart.Month == AnchorUtc.Month ? AnchorUtc.Day : daysInMonth;

                var billId = NextGuid(faker.Random);
                var monthlyCost = 0m;

                for (var day = 1; day <= activeDays; day++)
                {
                    var consumption = Math.Round(faker.Random.Decimal(7.0m, 22.0m), 4);
                    runningReading = Math.Round(runningReading + consumption, 4);
                    var dayCost = Math.Round(consumption * ratePerKwh, 2);
                    monthlyCost += dayCost;

                    billDays.Add(new BillDay
                    {
                        Id = NextGuid(faker.Random),
                        BillId = billId,
                        Date = new DateTime(monthStart.Year, monthStart.Month, day, 0, 0, 0, DateTimeKind.Utc),
                        Reading = runningReading,
                        Consumption = consumption,
                        Cost = dayCost
                    });
                }

                var dueDate = monthStart.AddMonths(1).AddDays(4);
                var (status, paidOn) = ResolveBillStatus(monthOffset, c, dueDate);

                bills.Add(new Bill
                {
                    Id = billId,
                    CustomerId = customer.Id,
                    MeterId = meter.Id,
                    Month = $"{monthStart:yyyy-MM}",
                    Amount = Math.Round(monthlyCost, 2),
                    DueDate = dueDate,
                    Status = status,
                    PaidOn = paidOn
                });
            }
        }

        return (bills, billDays);
    }

    private static (BillStatus Status, DateTime? PaidOn) ResolveBillStatus(
        int monthOffset,
        int customerIndex,
        DateTime dueDate)
    {
        if (monthOffset == 11)
        {
            return (BillStatus.Pending, null);
        }

        if (monthOffset == 10 && customerIndex % 4 == 0)
        {
            return (BillStatus.Pending, null);
        }

        if ((monthOffset + customerIndex) % 9 == 0)
        {
            return (BillStatus.Overdue, null);
        }

        return (BillStatus.Paid, dueDate.AddDays(-2));
    }

    private static List<Alert> CreateAlerts(
        Faker faker,
        List<Zone> zones,
        List<Meter> meters)
    {
        var alerts = new List<Alert>();
        var alertTypes = new[] { "HighConsumption", "LowConsumption", "AbnormalFrequency", "InactiveMeter" };
        var severities = new[] { AlertSeverity.Critical, AlertSeverity.Warning, AlertSeverity.Info };
        var statuses = new[] { AlertStatus.Open, AlertStatus.Acknowledged, AlertStatus.Resolved };

        for (var z = 0; z < zones.Count; z++)
        {
            var zone = zones[z];
            var zoneMeters = meters.Where(m => m.ZoneId == zone.Id).ToList();

            for (var i = 0; i < 8; i++)
            {
                Guid? meterId = i == 7 ? null : zoneMeters[i % zoneMeters.Count].Id;
                alerts.Add(new Alert
                {
                    Id = NextGuid(faker.Random),
                    ZoneId = zone.Id,
                    MeterId = meterId,
                    Type = alertTypes[(z + i) % alertTypes.Length],
                    Severity = severities[(z + i) % severities.Length],
                    Status = statuses[(z + i) % statuses.Length],
                    CreatedUtc = AnchorUtc.AddHours(-(z * 12 + i * 7))
                });
            }
        }

        return alerts;
    }

    private static List<Notification> CreateNotifications(
        Faker faker,
        ApplicationUser enterpriseAdmin,
        List<ApplicationUser> zoneAdmins,
        List<ApplicationUser> customers,
        List<Zone> zones)
    {
        var notifications = new List<Notification>();
        var recipients = new List<ApplicationUser> { enterpriseAdmin };
        recipients.AddRange(zoneAdmins);
        recipients.AddRange(customers.Take(5));

        for (var i = 0; i < 30; i++)
        {
            var recipient = recipients[i % recipients.Count];
            var zone = zones[i % zones.Count];
            notifications.Add(new Notification
            {
                Id = NextGuid(faker.Random),
                RecipientUserId = recipient.Id,
                Type = i % 3 == 0 ? "Alert" : i % 3 == 1 ? "Billing" : "System",
                Message = i % 3 == 0
                    ? $"Threshold alert raised in {zone.Name} requiring review."
                    : i % 3 == 1
                        ? "Monthly bill statement generated for 2026-12."
                        : $"Zone {zone.Name} meter reading batch synced.",
                IsRead = i % 2 == 1,
                CreatedUtc = AnchorUtc.AddHours(-(i * 5 + 1)),
                RelatedResource = i % 3 == 0 ? $"Zone/{zone.Id}" : null
            });
        }

        return notifications;
    }

    private static List<AuditLog> CreateAuditLogs(
        Faker faker,
        ApplicationUser enterpriseAdmin,
        List<ApplicationUser> zoneAdmins,
        List<ApplicationUser> customers,
        List<Zone> zones,
        List<Meter> meters)
    {
        var logs = new List<AuditLog>();
        var actors = new List<ApplicationUser> { enterpriseAdmin };
        actors.AddRange(zoneAdmins);
        actors.AddRange(customers.Take(4));

        var templates = new (string Action, string Resource, string Outcome)[]
        {
            ("Auth.Login", "User", "Success"),
            ("Zone.Update", "Zone", "Success"),
            ("Meter.Read", "Meter", "Success"),
            ("Settings.Update", "ZoneSettings", "Success"),
            ("Bill.View", "Bill", "Success"),
            ("Import.Validate", "ImportJob", "Success")
        };

        for (var i = 0; i < 48; i++)
        {
            var actor = actors[i % actors.Count];
            var template = templates[i % templates.Length];
            var resourceId = template.Resource switch
            {
                "Zone" or "ZoneSettings" => zones[i % zones.Count].Id.ToString(),
                "Meter" => meters[i % meters.Count].Id.ToString(),
                _ => actor.Id.ToString()
            };

            logs.Add(new AuditLog
            {
                Id = NextGuid(faker.Random),
                ActorUserId = actor.Id,
                Action = template.Action,
                Resource = template.Resource,
                ResourceId = resourceId,
                Outcome = template.Outcome,
                Metadata = $"{{\"role\":\"{actor.Role}\",\"source\":\"seed\"}}",
                TimestampUtc = AnchorUtc.AddHours(-(i * 3 + 2))
            });
        }

        return logs;
    }

    private static List<ZoneSettings> CreateZoneSettings(Faker faker, List<Zone> zones)
    {
        return zones.Select((zone, idx) => new ZoneSettings
        {
            Id = NextGuid(faker.Random),
            ZoneId = zone.Id,
            HighConsumptionThresholdKwh = 45m + idx * 5m,
            LowConsumptionThresholdKwh = 1.5m,
            AbnormalReadingFrequencyPerDay = 30,
            InactiveMeterDays = 7,
            EmailNotificationsEnabled = true,
            SmsNotificationsEnabled = idx % 2 == 0,
            InAppNotificationsEnabled = true,
            UpdatedUtc = AnchorUtc.AddDays(-10)
        }).ToList();
    }

    private static string GenerateIndianPhone(Randomizer random)
    {
        return $"+91-9{random.Int(100000000, 999999999)}";
    }

    private static Guid NextGuid(Randomizer random)
    {
        return new Guid(random.Bytes(16));
    }

    private static void EnsureIdentitySuccess(IdentityResult result, string context)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new InvalidOperationException($"Identity operation failed while {context}: {errors}");
        }
    }
}
