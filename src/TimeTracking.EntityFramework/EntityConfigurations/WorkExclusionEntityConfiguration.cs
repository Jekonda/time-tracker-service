using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.EntityConfigurations;

public class WorkExclusionEntityConfiguration : IEntityTypeConfiguration<WorkExclusionEntity>
{
    public void Configure(EntityTypeBuilder<WorkExclusionEntity> entity)
    {
        entity.ToTable("work_exclusions");
        entity.HasKey(exclusion => exclusion.Id);
        entity.HasIndex(exclusion => new { exclusion.UserId, exclusion.StartAt, exclusion.EndAt });
        entity.Property(exclusion => exclusion.Id).HasColumnName("id");
        entity.Property(exclusion => exclusion.UserId).HasColumnName("user_id");
        entity.Property(exclusion => exclusion.Type).HasColumnName("type_exclusion").HasMaxLength(64);
        entity.Property(exclusion => exclusion.StartAt).HasColumnName("start_datetime");
        entity.Property(exclusion => exclusion.EndAt).HasColumnName("end_datetime");
        entity.Property(exclusion => exclusion.CreatedAt).HasColumnName("created_at");
    }
}
