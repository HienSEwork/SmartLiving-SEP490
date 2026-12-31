using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class LocalServiceConfiguration : IEntityTypeConfiguration<LocalService>
{
    public void Configure(EntityTypeBuilder<LocalService> builder)
    {
        builder.ToTable("LocalServices", t =>
        {
            t.HasCheckConstraint("CK_LocalServices_PublishStatus", ModelConstraints.In("PublishStatus", PublishStatus.Draft, PublishStatus.AwaitingSponsor, PublishStatus.Pending, PublishStatus.Published, PublishStatus.Unpublished, PublishStatus.Rejected));
            t.HasCheckConstraint("CK_LocalServices_Price", "(PriceFrom IS NULL OR PriceFrom >= 0) AND (PriceTo IS NULL OR PriceFrom IS NULL OR PriceTo >= PriceFrom)");
            t.HasCheckConstraint("CK_LocalServices_Latitude", "Latitude IS NULL OR Latitude BETWEEN -90 AND 90");
            t.HasCheckConstraint("CK_LocalServices_Longitude", "Longitude IS NULL OR Longitude BETWEEN -180 AND 180");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.PriceFrom).HasPrecision(18, 2);
        builder.Property(x => x.PriceTo).HasPrecision(18, 2);
        builder.Property(x => x.PriceNote).HasMaxLength(80);
        builder.Property(x => x.OpeningHours).HasMaxLength(80);
        builder.Property(x => x.ImageUrl).HasMaxLength(500);
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.PublishStatus).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.ProviderId);
        builder.HasIndex(x => new { x.CategoryId, x.PublishStatus });
        builder.HasOne<ServiceProvider>().WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ServiceCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(x => x.CategoryIds);
        // Owned, so the categories are always loaded together with their service.
        builder.OwnsMany(x => x.OtherCategories, other =>
        {
            other.ToTable("LocalServiceCategories");
            other.WithOwner().HasForeignKey("ServiceId");
            other.HasKey("ServiceId", nameof(LocalServiceCategory.CategoryId));
            other.HasOne<ServiceCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(x => x.OtherCategories).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SponsorConfirmedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
