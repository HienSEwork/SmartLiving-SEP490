using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
{
    public void Configure(EntityTypeBuilder<InvoiceItem> builder)
    {
        builder.ToTable("InvoiceItems", t =>
        {
            t.HasCheckConstraint("CK_InvoiceItems_ItemType", ModelConstraints.In("ItemType", InvoiceItemType.Electricity, InvoiceItemType.Water, InvoiceItemType.Service, InvoiceItemType.Adjustment));
            t.HasCheckConstraint("CK_InvoiceItems_Quantity", "Quantity >= 0 AND UnitPrice >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ItemType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(12, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasIndex(x => x.InvoiceId);
        // BR-27: a reading is charged by at most one bill line.
        builder.HasIndex(x => x.MeterReadingId, "UX_InvoiceItems_MeterReading").IsUnique().HasFilter("MeterReadingId IS NOT NULL");
        builder.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MeterReading>().WithMany().HasForeignKey(x => x.MeterReadingId).OnDelete(DeleteBehavior.Restrict);
    }
}
