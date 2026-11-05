using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.ToTable("MeterReadings", t =>
        {
            t.HasCheckConstraint("CK_MeterReadings_UtilityType", ModelConstraints.In("UtilityType", UtilityType.Electricity, UtilityType.Water));
            t.HasCheckConstraint("CK_MeterReadings_ReadingKind", ModelConstraints.In("ReadingKind", ReadingKind.Periodic, ReadingKind.Starting, ReadingKind.Closing));
            t.HasCheckConstraint("CK_MeterReadings_Index", "PreviousIndex >= 0 AND CurrentIndex >= PreviousIndex");
            t.HasCheckConstraint("CK_MeterReadings_PeriodMonth", "PeriodMonth LIKE '____-__'");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UtilityType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
        builder.Property(x => x.ReadingKind).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PreviousIndex).HasPrecision(12, 2).IsConcurrencyToken();
        builder.Property(x => x.CurrentIndex).HasPrecision(12, 2).IsConcurrencyToken();
        builder.Property(x => x.IsBilled).IsConcurrencyToken();
        builder.Property(x => x.PhotoUrl).HasMaxLength(500);
        builder.Property(x => x.Note).HasMaxLength(300);
        builder.Ignore(x => x.Consumption);
        builder.HasIndex(x => new { x.RoomId, x.UtilityType, x.PeriodMonth, x.ReadingKind }).IsUnique();
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.RecordedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
