using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class IdentityDocumentConfiguration : IEntityTypeConfiguration<IdentityDocument>
{
    public void Configure(EntityTypeBuilder<IdentityDocument> builder)
    {
        builder.ToTable("IdentityDocuments", t =>
        {
            t.HasCheckConstraint("CK_IdentityDocuments_DocType", ModelConstraints.In("DocType", IdentityDocumentType.IdCard, IdentityDocumentType.Passport, IdentityDocumentType.StudentCard, IdentityDocumentType.Other));
            t.HasCheckConstraint("CK_IdentityDocuments_Status", ModelConstraints.In("Status", IdentityDocumentStatus.Uploaded, IdentityDocumentStatus.Reviewed, IdentityDocumentStatus.Rejected));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.FileUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.HasIndex(x => x.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
