using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.EntityConfigurations;

public class AttendanceRecordEntityConfiguration : IEntityTypeConfiguration<AttendanceRecordEntity>
{
    public void Configure(EntityTypeBuilder<AttendanceRecordEntity> entity)
    {
        entity.ToTable("attendance_records");
        entity.HasKey(record => record.Id);
        entity.HasIndex(record => new { record.UserId, record.WorkDate });
        entity.HasIndex(record => record.CheckInAt);
        entity.Property(record => record.Id).HasColumnName("id");
        entity.Property(record => record.UserId).HasColumnName("user_id");
        entity.Property(record => record.CardUid).HasColumnName("card_uid").HasMaxLength(128).IsRequired();
        entity.Property(record => record.WorkDate).HasColumnName("work_date");
        entity.Property(record => record.CheckInAt).HasColumnName("check_in_at");
        entity.Property(record => record.CheckOutAt).HasColumnName("check_out_at");
        entity.Property(record => record.CreatedAt).HasColumnName("created_at");
        entity.Property(record => record.UpdatedAt).HasColumnName("updated_at");
    }
}
