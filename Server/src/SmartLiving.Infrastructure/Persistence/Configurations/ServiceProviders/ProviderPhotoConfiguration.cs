using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class ProviderPhotoConfiguration : IEntityTypeConfiguration<ProviderPhoto>
{
    public void Configure(EntityTypeBuilder<ProviderPhoto> builder)
    {
        builder.ToTable("ProviderPhotos", t =>
            t.HasCheckConstraint("CK_ProviderPhotos_Kind", ModelConstraints.In("Kind", ProviderPhotoKind.Storefront, ProviderPhotoKind.Closeup)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).HasMaxLength(12).IsRequired();
        builder.Property(x => x.FileUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.ProviderId, x.Kind });
        builder.HasOne<ServiceProvider>().WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
    }
}
