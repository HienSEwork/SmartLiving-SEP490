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
            // "ResidentShare <= TotalCost" is checked by the code and by the SQL Server script (SQLite compares decimals as text).
            t.HasCheckConstraint("CK_MaintenanceAssessments_Cost", "TotalCost >= 0 AND ResidentShare >= 0");
            t.HasCheckConstraint("CK_MaintenanceAssessments_Breakdown",
                "(MaterialCost IS NULL AND LaborCost IS NULL) OR (MaterialCost >= 0 AND LaborCost >= 0 AND TotalCost = MaterialCost + LaborCost)");
            t.HasCheckConstraint("CK_MaintenanceAssessments_ShareStatus", ModelConstraints.In("ShareStatus", [.. ResidentShareStatus.All]));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CostParty).HasMaxLength(10).IsRequired();
        builder.Property(x => x.MaterialCost).HasPrecision(18, 2);
        builder.Property(x => x.LaborCost).HasPrecision(18, 2);
        builder.Property(x => x.TotalCost).HasPrecision(18, 2);
        builder.Property(x => x.ResidentShare).HasPrecision(18, 2);
        builder.Property(x => x.Note).HasMaxLength(300);
        // A share cannot be answered, collected, waived or billed twice at the same moment.
        builder.Property(x => x.ShareStatus).HasMaxLength(10).IsRequired().HasDefaultValue(ResidentShareStatus.None).IsConcurrencyToken();
        builder.Property(x => x.SettlementNote).HasMaxLength(300);
        builder.Property(x => x.ResidentNote).HasMaxLength(300);
        builder.HasIndex(x => x.RequestId).IsUnique();
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AssessedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SettledBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MonthlyDue>().WithMany().HasForeignKey(x => x.MonthlyDueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RentalContract>().WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ContractId);
    }
}
