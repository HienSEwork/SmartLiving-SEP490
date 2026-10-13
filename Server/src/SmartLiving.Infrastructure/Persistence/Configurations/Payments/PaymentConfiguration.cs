using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", t =>
        {
            t.HasCheckConstraint("CK_Payments_Method", ModelConstraints.In("Method", PaymentMethod.Cash, PaymentMethod.BankTransfer));
            t.HasCheckConstraint("CK_Payments_Status", ModelConstraints.In("Status", PaymentStatus.Pending, PaymentStatus.Confirmed, PaymentStatus.Rejected));
            t.HasCheckConstraint("CK_Payments_Amount", "Amount > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Method).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReferenceCode).HasMaxLength(100);
        builder.Property(x => x.EvidenceUrl).HasMaxLength(500);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.MonthlyDueId);
        builder.HasOne<MonthlyDue>().WithMany().HasForeignKey(x => x.MonthlyDueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.RecordedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ConfirmedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
