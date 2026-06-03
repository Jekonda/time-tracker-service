using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.EntityConfigurations;

public class OutboxMessageEntityConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> entity)
    {
        entity.ToTable("outbox_messages");
        entity.HasKey(message => message.Id);
        entity.HasIndex(message => new { message.ProcessedAt, message.RetryCount, message.CreatedAt });
        entity.HasIndex(message => message.CreatedAt);
        entity.Property(message => message.Id).HasColumnName("id");
        entity.Property(message => message.EventType).HasColumnName("event_type").HasMaxLength(128).IsRequired();
        entity.Property(message => message.RoutingKey).HasColumnName("routing_key").HasMaxLength(128).IsRequired();
        entity.Property(message => message.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        entity.Property(message => message.OccurredAt).HasColumnName("occurred_at");
        entity.Property(message => message.CreatedAt).HasColumnName("created_at");
        entity.Property(message => message.ProcessedAt).HasColumnName("processed_at");
        entity.Property(message => message.FailedAt).HasColumnName("failed_at");
        entity.Property(message => message.RetryCount).HasColumnName("retry_count");
        entity.Property(message => message.LastError).HasColumnName("last_error");
    }
}
