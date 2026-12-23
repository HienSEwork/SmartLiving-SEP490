using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceAssignmentConfiguration : IEntityTypeConfiguration<MaintenanceAssignment>
{
    public void Configure(EntityTypeBuilder<MaintenanceAssignment> builder)
    {
        builder.ToTable("MaintenanceAssignments", t =>
        {
            t.HasCheckConstraint("CK_MaintenanceAssignments_Status", ModelConstraints.In("Status", AssignmentStatus.Active, AssignmentStatus.Reassigned, AssignmentStatus.Cancelled, AssignmentStatus.Completed));
            t.HasCheckConstraint("CK_MaintenanceAssignments_CostLimit", "CostLimit IS NULL OR CostLimit >= 0");
            t.HasCheckConstraint("CK_MaintenanceAssignments_Duration", "DurationMinutes BETWEEN 30 AND 480");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Note).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.QuoteRequired).HasDefaultValue(false);
        builder.Property(x => x.CostLimit).HasPrecision(18, 2);
        builder.HasIndex(x => x.RequestId, "UX_MaintenanceAssignments_ActiveRequest").IsUnique().HasFilter("Status = 'Active'");
        builder.HasIndex(x => new { x.TechnicianId, x.Status });
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Technician>().WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
