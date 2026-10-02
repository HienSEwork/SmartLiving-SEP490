using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Configurations;

public sealed class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.ToTable("MaintenanceRequests", t =>
        {
            t.HasCheckConstraint("CK_MaintenanceRequests_Priority", ModelConstraints.In("Priority", MaintenancePriority.Low, MaintenancePriority.Medium, MaintenancePriority.High, MaintenancePriority.Urgent));
            t.HasCheckConstraint("CK_MaintenanceRequests_Status", ModelConstraints.In("Status", MaintenanceRequestStatus.Pending, MaintenanceRequestStatus.Assigned, MaintenanceRequestStatus.InProgress, MaintenanceRequestStatus.Completed, MaintenanceRequestStatus.Closed, MaintenanceRequestStatus.Rejected, MaintenanceRequestStatus.Cancelled));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNo).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.RequestNo).IsUnique();
        builder.Property(x => x.Category).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Priority).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.Property(x => x.CancelReason).HasMaxLength(300);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.RoomId, x.Status });
        builder.HasIndex(x => x.ResidentId);
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
    }
}
