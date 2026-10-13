using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class OccupancyConfiguration : IEntityTypeConfiguration<Occupancy>
{
    public void Configure(EntityTypeBuilder<Occupancy> builder)
    {
        builder.ToTable("Occupancies", t =>
        {
            t.HasCheckConstraint("CK_Occupancies_Status", ModelConstraints.In("Status", OccupancyStatus.Assigned, OccupancyStatus.Active, OccupancyStatus.CheckedOut, OccupancyStatus.Transferred));
            t.HasCheckConstraint("CK_Occupancies_Dates", "CheckOutDate IS NULL OR CheckOutDate >= CheckInDate");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TempResidenceNote).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.RoomId);
        builder.HasIndex(x => x.ResidentId);
        // BR-23: one current representative per room; a resident lives in one room at a time.
        builder.HasIndex(x => x.RoomId, "UX_Occupancies_Representative").IsUnique()
            .HasFilter("IsRepresentative = 1 AND Status IN ('Assigned', 'Active')");
        builder.HasIndex(x => x.ResidentId, "UX_Occupancies_CurrentResident").IsUnique()
            .HasFilter("Status IN ('Assigned', 'Active')");
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Occupancy>().WithMany().HasForeignKey(x => x.TransferredFromId).OnDelete(DeleteBehavior.Restrict);
    }
}
