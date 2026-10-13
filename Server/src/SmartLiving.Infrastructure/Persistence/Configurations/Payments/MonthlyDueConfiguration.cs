using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MonthlyDueConfiguration : IEntityTypeConfiguration<MonthlyDue>
{
    public void Configure(EntityTypeBuilder<MonthlyDue> builder)
    {
        builder.ToTable("MonthlyDues", t =>
        {
            t.HasCheckConstraint("CK_MonthlyDues_Status", ModelConstraints.In("Status", MonthlyDueStatus.Unpaid, MonthlyDueStatus.PartiallyPaid, MonthlyDueStatus.Paid, MonthlyDueStatus.Overdue, MonthlyDueStatus.Cancelled));
            t.HasCheckConstraint("CK_MonthlyDues_Amounts", "RentAmount >= 0 AND UtilityAmount >= 0 AND OtherAmount >= 0 AND TotalAmount = RentAmount + UtilityAmount + OtherAmount AND PaidAmount >= 0");
            t.HasCheckConstraint("CK_MonthlyDues_PeriodMonth", "PeriodMonth LIKE '____-__'");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
        builder.Property(x => x.RentAmount).HasPrecision(18, 2);
        builder.Property(x => x.UtilityAmount).HasPrecision(18, 2);
        builder.Property(x => x.OtherAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        // BR-48: one due per contract per period.
        builder.HasIndex(x => new { x.ContractId, x.PeriodMonth }).IsUnique();
        builder.HasIndex(x => x.InvoiceId);
        builder.HasOne<RentalContract>().WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
