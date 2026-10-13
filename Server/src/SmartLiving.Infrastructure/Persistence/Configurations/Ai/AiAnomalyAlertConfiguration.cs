using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class AiAnomalyAlertConfiguration : IEntityTypeConfiguration<AiAnomalyAlert>
{
    public void Configure(EntityTypeBuilder<AiAnomalyAlert> builder)
    {
        builder.ToTable("AiAnomalyAlerts", t =>
        {
            t.HasCheckConstraint("CK_AiAnomalyAlerts_UtilityType", ModelConstraints.In("UtilityType", UtilityType.Electricity, UtilityType.Water));
            t.HasCheckConstraint("CK_AiAnomalyAlerts_Severity", ModelConstraints.In("Severity", AlertSeverity.Low, AlertSeverity.Medium, AlertSeverity.High));
            t.HasCheckConstraint("CK_AiAnomalyAlerts_Status", ModelConstraints.In("Status", AlertStatus.Open, AlertStatus.Acknowledged, AlertStatus.Dismissed));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UtilityType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.BaselineValue).HasPrecision(12, 2);
        builder.Property(x => x.CurrentValue).HasPrecision(12, 2);
        builder.Property(x => x.DeviationPercent).HasPrecision(7, 2);
        builder.Property(x => x.Severity).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.MeterReadingId).IsUnique();
        builder.HasIndex(x => new { x.RoomId, x.Status });
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MeterReading>().WithMany().HasForeignKey(x => x.MeterReadingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AcknowledgedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
