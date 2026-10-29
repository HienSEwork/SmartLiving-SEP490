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
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MaterialCost).HasPrecision(18, 2);
        builder.Property(x => x.LaborCost).HasPrecision(18, 2);
        builder.Property(x => x.TotalCost).HasPrecision(18, 2);
        builder.Property(x => x.Note).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DecisionNote).HasMaxLength(300);
        builder.HasIndex(x => x.AssignmentId, "UX_MaintenanceQuotes_PendingAssignment").IsUnique().HasFilter("Status = 'Pending'");
        builder.HasIndex(x => new { x.RequestId, x.SubmittedAt });
        builder.HasOne<MaintenanceAssignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.DecidedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
