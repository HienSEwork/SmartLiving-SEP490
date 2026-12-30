using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceQuoteConfiguration : IEntityTypeConfiguration<MaintenanceQuote>
{
    public void Configure(EntityTypeBuilder<MaintenanceQuote> builder)
    {
        builder.ToTable("MaintenanceQuotes", t =>
        {
            t.HasCheckConstraint("CK_MaintenanceQuotes_Status", ModelConstraints.In("Status", [.. QuoteStatus.All]));
            t.HasCheckConstraint("CK_MaintenanceQuotes_Cost",
                "MaterialCost >= 0 AND LaborCost >= 0 AND TotalCost = MaterialCost + LaborCost AND TotalCost > 0");
            t.HasCheckConstraint("CK_MaintenanceQuotes_ResidentConsent", ModelConstraints.In("ResidentConsent", [.. ResidentConsent.All]));
            t.HasCheckConstraint("CK_MaintenanceQuotes_CostParty",
                "CostParty IS NULL OR CostParty IN ('Owner', 'Resident', 'Shared')");
            t.HasCheckConstraint("CK_MaintenanceQuotes_ResidentShare",
                // "<= TotalCost" is checked by the code and by the SQL Server script (SQLite compares decimals as text).
                "ResidentShare IS NULL OR ResidentShare >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MaterialCost).HasPrecision(18, 2);
        builder.Property(x => x.LaborCost).HasPrecision(18, 2);
        builder.Property(x => x.TotalCost).HasPrecision(18, 2);
        builder.Property(x => x.Note).HasMaxLength(500).IsRequired();
        // BR-38: two people deciding on the same quote at once - the second save fails instead of overwriting the first.
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
        builder.Property(x => x.DecisionNote).HasMaxLength(300);
        builder.Property(x => x.CostParty).HasMaxLength(10);
        builder.Property(x => x.ResidentShare).HasPrecision(18, 2);
        builder.Property(x => x.ResidentConsent).HasMaxLength(20).IsRequired().HasDefaultValue(ResidentConsent.NotNeeded).IsConcurrencyToken();
        builder.Property(x => x.ResidentNote).HasMaxLength(300);
        builder.HasIndex(x => x.AssignmentId, "UX_MaintenanceQuotes_PendingAssignment").IsUnique().HasFilter("Status = 'Pending'");
        builder.HasIndex(x => new { x.RequestId, x.SubmittedAt });
        builder.HasOne<MaintenanceAssignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.DecidedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
