using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices", t =>
        {
            t.HasCheckConstraint("CK_Invoices_Status", ModelConstraints.In("Status", InvoiceStatus.Draft, InvoiceStatus.Issued, InvoiceStatus.Paid, InvoiceStatus.Void));
            t.HasCheckConstraint("CK_Invoices_Amounts", "SubtotalAmount >= 0 AND TotalAmount >= 0");
            t.HasCheckConstraint("CK_Invoices_PeriodMonth", "PeriodMonth LIKE '____-__'");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNo).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.InvoiceNo).IsUnique();
        builder.Property(x => x.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.AdjustmentAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.VoidReason).HasMaxLength(300);
        builder.Property(x => x.RowVersion).IsRowVersion();
        // BR-30: one official (non-void) bill per room per period.
        builder.HasIndex(x => new { x.RoomId, x.PeriodMonth }, "UX_Invoices_RoomPeriod").IsUnique().HasFilter("Status <> 'Void'");
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Occupancy>().WithMany().HasForeignKey(x => x.OccupancyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
