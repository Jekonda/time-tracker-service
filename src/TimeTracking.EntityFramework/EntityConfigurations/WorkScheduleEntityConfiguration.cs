using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.EntityConfigurations;

public class WorkScheduleEntityConfiguration : IEntityTypeConfiguration<WorkScheduleEntity>
{
    public void Configure(EntityTypeBuilder<WorkScheduleEntity> entity)
    {
        var daysConverter = new ValueConverter<List<DayOfWeek>, string>(
            days => string.Join(',', days.Select(day => ((int)day).ToString(CultureInfo.InvariantCulture))),
            value => string.IsNullOrWhiteSpace(value)
                ? new List<DayOfWeek>()
                : value.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(item => (DayOfWeek)int.Parse(item, CultureInfo.InvariantCulture))
                    .ToList());

        var daysComparer = new ValueComparer<List<DayOfWeek>>(
            (left, right) => left != null && right != null && left.SequenceEqual(right),
            value => value.Aggregate(0, (hash, day) => HashCode.Combine(hash, day.GetHashCode())),
            value => value.ToList());

        entity.ToTable("work_schedules");
        entity.HasKey(schedule => schedule.UserId);
        entity.Property(schedule => schedule.UserId).HasColumnName("user_id").ValueGeneratedNever();
        entity.Property(schedule => schedule.StartTime).HasColumnName("start_time");
        entity.Property(schedule => schedule.EndTime).HasColumnName("end_time");
        entity.Property(schedule => schedule.Days).HasColumnName("days").HasConversion(daysConverter);
        entity.Property(schedule => schedule.Days).Metadata.SetValueComparer(daysComparer);
        entity.Property(schedule => schedule.FreeSchedule).HasColumnName("free_schedule");
        entity.Property(schedule => schedule.UpdatedAt).HasColumnName("updated_at");
    }
}
