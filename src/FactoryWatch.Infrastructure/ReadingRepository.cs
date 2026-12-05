using FactoryWatch.Application;
using FactoryWatch.Domain;
using Microsoft.EntityFrameworkCore;

namespace FactoryWatch.Infrastructure;

public class ReadingRepository : IReadingRepository
{
    private readonly AppDbContext _db;
    public ReadingRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(Reading reading, CancellationToken ct = default)
    {
        _db.Readings.Add(reading);
        await _db.SaveChangesAsync(ct);
    }

    public Task<List<Reading>> GetAsync(string? sensorId, int page, int pageSize, CancellationToken ct = default) =>
        _db.Readings
            .Where(r => sensorId == null || r.SensorId == sensorId)
            .OrderByDescending(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

    public Task<List<Reading>> GetAlertsAsync(int limit, CancellationToken ct = default) =>
        _db.Readings.Where(r => r.IsAlert).OrderByDescending(r => r.Id).Take(limit).ToListAsync(ct);

    public Task<Reading?> GetLatestAsync(string sensorId, CancellationToken ct = default) =>
        _db.Readings.Where(r => r.SensorId == sensorId).OrderByDescending(r => r.Id).FirstOrDefaultAsync(ct);

    public Task<List<Reading>> GetForReportAsync(int max, string? sensorId, CancellationToken ct = default) =>
        _db.Readings
            .Where(r => sensorId == null || r.SensorId == sensorId)
            .OrderByDescending(r => r.Id).Take(max).OrderBy(r => r.Id)
            .ToListAsync(ct);

    public Task<int> DeleteAllAsync(CancellationToken ct = default) =>
        _db.Readings.ExecuteDeleteAsync(ct);
}
