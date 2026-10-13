using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceAssignmentConfiguration : IEntityTypeConfiguration<MaintenanceAssignment>
{
    public void Configure(EntityTypeBuilder<MaintenanceAssignment> builder)
    {
        builder.ToTable("MaintenanceAssignments", t => t.HasCheckConstraint("CK_MaintenanceAssignments_Status", ModelConstraints.In("Status", AssignmentStatus.Active, AssignmentStatus.Reassigned, AssignmentStatus.Cancelled, AssignmentStatus.Completed)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Note).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.RequestId, "UX_MaintenanceAssignments_ActiveRequest").IsUnique().HasFilter("Status = 'Active'");
        builder.HasIndex(x => new { x.TechnicianId, x.Status });
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Technician>().WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
