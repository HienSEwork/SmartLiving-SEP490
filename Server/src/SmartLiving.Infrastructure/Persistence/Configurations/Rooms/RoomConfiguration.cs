using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms", t =>
        {
            t.HasCheckConstraint("CK_Rooms_Status", ModelConstraints.In("Status", RoomStatus.Vacant, RoomStatus.Occupied, RoomStatus.Maintenance, RoomStatus.Inactive));
            t.HasCheckConstraint("CK_Rooms_MonthlyPrice", "MonthlyPrice >= 0");
            t.HasCheckConstraint("CK_Rooms_Capacity", "Capacity BETWEEN 1 AND 20");
            t.HasCheckConstraint("CK_Rooms_Area", "Area IS NULL OR Area > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoomCode).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.MiniHouseId, x.RoomCode }).IsUnique();
        builder.Property(x => x.Area).HasPrecision(8, 2);
        builder.Property(x => x.MonthlyPrice).HasPrecision(18, 2);
        builder.Property(x => x.ElectricMeterCode).HasMaxLength(50);
        builder.Property(x => x.WaterMeterCode).HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasOne<MiniHouse>().WithMany().HasForeignKey(x => x.MiniHouseId).OnDelete(DeleteBehavior.Restrict);
    }
}
