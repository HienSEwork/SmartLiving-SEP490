using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceTaskConfiguration : IEntityTypeConfiguration<MaintenanceTask>
{
    public void Configure(EntityTypeBuilder<MaintenanceTask> builder)
    {
        builder.ToTable("MaintenanceTasks", t =>
        {
            t.HasCheckConstraint("CK_MaintenanceTasks_Progress", ModelConstraints.In("Progress", [.. TaskProgress.All]));
            t.HasCheckConstraint("CK_MaintenanceTasks_FailureCode", ModelConstraints.In("FailureCode", [.. TaskFailureCode.All]));
            t.HasCheckConstraint("CK_MaintenanceTasks_Cost", "(MaterialCost IS NULL OR MaterialCost >= 0) AND (LaborCost IS NULL OR LaborCost >= 0)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Progress).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.Property(x => x.Result).HasMaxLength(500);
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.Property(x => x.FailureCode).HasMaxLength(30);
        builder.Property(x => x.MaterialCost).HasPrecision(18, 2);
        builder.Property(x => x.LaborCost).HasPrecision(18, 2);
        builder.HasIndex(x => x.AssignmentId).IsUnique();
        builder.HasOne<MaintenanceAssignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
