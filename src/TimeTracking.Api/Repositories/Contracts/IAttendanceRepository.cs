using TimeTracking.Api.Models;

namespace TimeTracking.Api.Repositories.Contracts;

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetOpenRecordAsync(long userId, DateOnly workDate, CancellationToken cancellationToken);
    Task<bool> HasClosedRecordAsync(long userId, DateOnly workDate, CancellationToken cancellationToken);
    Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken);
    Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken);
    Task<IReadOnlyList<AttendanceRecord>> GetByUserAsync(long userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, int limit, CancellationToken cancellationToken);
    Task<IReadOnlyList<AttendanceRecord>> GetAllAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, int limit, CancellationToken cancellationToken);
}
