using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceAssessmentConfiguration : IEntityTypeConfiguration<MaintenanceAssessment>
{
    public void Configure(EntityTypeBuilder<MaintenanceAssessment> builder)
    {
        builder.ToTable("MaintenanceAssessments", t =>
        {
            t.HasCheckConstraint("CK_MaintenanceAssessments_CostParty", ModelConstraints.In("CostParty", CostParty.Owner, CostParty.Resident, CostParty.Shared));
            t.HasCheckConstraint("CK_MaintenanceAssessments_Cost", "TotalCost >= 0 AND ResidentShare >= 0 AND ResidentShare <= TotalCost");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CostParty).HasMaxLength(10).IsRequired();
        builder.Property(x => x.TotalCost).HasPrecision(18, 2);
        builder.Property(x => x.ResidentShare).HasPrecision(18, 2);
        builder.Property(x => x.Note).HasMaxLength(300);
        builder.HasIndex(x => x.RequestId).IsUnique();
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AssessedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
