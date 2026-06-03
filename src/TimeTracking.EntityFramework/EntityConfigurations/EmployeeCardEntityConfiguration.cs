using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.EntityConfigurations;

public class EmployeeCardEntityConfiguration : IEntityTypeConfiguration<EmployeeCardEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeCardEntity> entity)
    {
        entity.ToTable("employee_cards");
        entity.HasKey(card => card.Id);
        entity.HasIndex(card => card.CardUid).IsUnique();
        entity.HasIndex(card => card.UserId);
        entity.Property(card => card.Id).HasColumnName("id");
        entity.Property(card => card.UserId).HasColumnName("user_id");
        entity.Property(card => card.CardUid).HasColumnName("card_uid").HasMaxLength(128).IsRequired();
        entity.Property(card => card.AssignedAt).HasColumnName("assigned_at");
    }
}
