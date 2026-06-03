using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly TimeTrackingDbContext _dbContext;

    public AttendanceRepository(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AttendanceRecord?> GetOpenRecordAsync(long userId, DateOnly workDate, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                record => record.UserId == userId && record.WorkDate == workDate && record.CheckOutAt == null,
                cancellationToken);

        return entity is null ? null : ToContract(entity);
    }

    public Task<bool> HasClosedRecordAsync(long userId, DateOnly workDate, CancellationToken cancellationToken) =>
        _dbContext.AttendanceRecords.AnyAsync(
            record => record.UserId == userId && record.WorkDate == workDate && record.CheckOutAt != null,
            cancellationToken);

    public Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        _dbContext.AttendanceRecords.Add(ToEntity(record));
        return Task.CompletedTask;
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.AttendanceRecords.FirstOrDefaultAsync(item => item.Id == record.Id, cancellationToken);
        if (entity is null)
        {
            entity = await _dbContext.AttendanceRecords.FirstAsync(
                item => item.UserId == record.UserId && item.WorkDate == record.WorkDate && item.CheckOutAt == null,
                cancellationToken);
        }

        entity.CardUid = record.CardUid;
        entity.WorkDate = record.WorkDate;
        entity.CheckInAt = record.CheckInAt;
        entity.CheckOutAt = record.CheckOutAt;
        entity.CreatedAt = record.CreatedAt;
        entity.UpdatedAt = record.UpdatedAt;
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByUserAsync(
        long userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int limit,
        CancellationToken cancellationToken) =>
        await BaseHistoryQuery(fromUtc, toUtc)
            .Where(record => record.UserId == userId)
            .Take(limit)
            .Select(record => new AttendanceRecord
            {
                Id = record.Id,
                UserId = record.UserId,
                CardUid = record.CardUid,
                WorkDate = record.WorkDate,
                CheckInAt = record.CheckInAt,
                CheckOutAt = record.CheckOutAt,
                CreatedAt = record.CreatedAt,
                UpdatedAt = record.UpdatedAt
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetAllAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int limit,
        CancellationToken cancellationToken) =>
        await BaseHistoryQuery(fromUtc, toUtc)
            .Take(limit)
            .Select(record => new AttendanceRecord
            {
                Id = record.Id,
                UserId = record.UserId,
                CardUid = record.CardUid,
                WorkDate = record.WorkDate,
                CheckInAt = record.CheckInAt,
                CheckOutAt = record.CheckOutAt,
                CreatedAt = record.CreatedAt,
                UpdatedAt = record.UpdatedAt
            })
            .ToListAsync(cancellationToken);

    private IQueryable<AttendanceRecordEntity> BaseHistoryQuery(DateTimeOffset fromUtc, DateTimeOffset toUtc) =>
        _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.CheckInAt >= fromUtc && record.CheckInAt < toUtc)
            .OrderByDescending(record => record.CheckInAt);

    private static AttendanceRecord ToContract(AttendanceRecordEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            CardUid = entity.CardUid,
            WorkDate = entity.WorkDate,
            CheckInAt = entity.CheckInAt,
            CheckOutAt = entity.CheckOutAt,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };

    private static AttendanceRecordEntity ToEntity(AttendanceRecord record) =>
        new()
        {
            Id = record.Id,
            UserId = record.UserId,
            CardUid = record.CardUid,
            WorkDate = record.WorkDate,
            CheckInAt = record.CheckInAt,
            CheckOutAt = record.CheckOutAt,
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt
        };
}
