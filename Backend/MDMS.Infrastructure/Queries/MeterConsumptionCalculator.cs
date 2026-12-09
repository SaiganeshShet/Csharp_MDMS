using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Queries;

internal sealed record ConsumptionReading(Guid MeterId, Guid ZoneId, string ZoneName, DateTime TimestampUtc, decimal ConsumptionKwh);

internal static class MeterConsumptionCalculator
{
    public static async Task<IReadOnlyList<ConsumptionReading>> GetAsync(
        IQueryable<MeterReading> source,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct)
    {
        var readings = await source
            .Where(r => r.Timestamp >= fromUtc && r.Timestamp <= toUtc)
            .OrderBy(r => r.MeterId)
            .ThenBy(r => r.Timestamp)
            .Select(r => new { r.MeterId, r.Meter.ZoneId, ZoneName = r.Meter.Zone.Name, r.Timestamp, r.ValueKwh })
            .ToListAsync(ct);

        if (readings.Count == 0)
        {
            return [];
        }

        var previousReadings = await source
            .Where(r => r.Timestamp < fromUtc)
            .GroupBy(r => r.MeterId)
            .Select(g => g.OrderByDescending(r => r.Timestamp).First())
            .Select(r => new { r.MeterId, r.ValueKwh })
            .ToListAsync(ct);
        var previousByMeter = previousReadings.ToDictionary(r => r.MeterId, r => r.ValueKwh);
        var consumptionReadings = new List<ConsumptionReading>(readings.Count);

        foreach (var reading in readings)
        {
            previousByMeter.TryGetValue(reading.MeterId, out var previousValue);
            consumptionReadings.Add(new(
                reading.MeterId,
                reading.ZoneId,
                reading.ZoneName,
                reading.Timestamp,
                reading.ValueKwh - previousValue));
            previousByMeter[reading.MeterId] = reading.ValueKwh;
        }

        return consumptionReadings;
    }
}
