using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MiniHouseDocumentConfiguration : IEntityTypeConfiguration<MiniHouseDocument>
{
    public void Configure(EntityTypeBuilder<MiniHouseDocument> builder)
    {
        builder.ToTable("MiniHouseDocuments", t => t.HasCheckConstraint("CK_MiniHouseDocuments_Kind", ModelConstraints.In("Kind", MiniHouseDocumentKind.Ownership, MiniHouseDocumentKind.BusinessLicense, MiniHouseDocumentKind.FireSafety, MiniHouseDocumentKind.Other)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FileUrl).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => x.MiniHouseId);
        builder.HasOne<MiniHouse>().WithMany().HasForeignKey(x => x.MiniHouseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
